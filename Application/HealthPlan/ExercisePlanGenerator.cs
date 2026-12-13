using Domain.Health;
using System.Globalization;
using static Domain.Health.MuscleGroups;

namespace ApplicationLibrary.HealthPlan
{
    /// <summary>
    /// Builds a weekly exercise plan from training goals, experience, equipment, limitations, schedule,
    /// session structure, progression and favourites. Pure and deterministic: the same inputs always give the same plan.
    /// </summary>
    public static class ExercisePlanGenerator
    {
        /// <summary>Time per strength set, including rest.</summary>
        public const int MinutesPerSet = 3;
        /// <summary>Time per set with short rests (intense sessions).</summary>
        public const int IntenseMinutesPerSet = 2;
        /// <summary>How far reps climb above the starting number before the next step (extra set or weight).</summary>
        public const int RepRange = 4;

        /// <summary>What a progression rate means per week.</summary>
        public sealed record ProgressionSettings(decimal RepsPerWeek, decimal DurationPercentPerWeek);

        public static ProgressionSettings? Settings(ProgressionRate rate) => rate switch
        {
            ProgressionRate.Gentle => new(0.5m, 5m),
            ProgressionRate.Steady => new(1m, 10m),
            ProgressionRate.Ambitious => new(2m, 15m),
            _ => null,
        };

        /// <summary>A sentence describing a progression rate, for the wizard and the plan notes.</summary>
        public static string DescribeProgression(ProgressionRate rate) => Settings(rate) is { } s
            ? $"Strength: {Reps(s.RepsPerWeek)}, and an extra set each time you reach {RepRange} reps above the start. Cardio and holds: {s.DurationPercentPerWeek.ToString("0", CultureInfo.CurrentCulture)} % longer each week, up to a limit."
            : "The plan stays the same every week until you rebuild it.";

        private static string Reps(decimal perWeek) => perWeek switch
        {
            0.5m => "one more rep every two weeks",
            1m => "one more rep each week",
            _ => $"{perWeek.ToString("0.#", CultureInfo.CurrentCulture)} more reps each week",
        };

        private sealed record Template(string Name, MuscleGroups[] Slots);

        private static readonly Template FullBodyDay = new("full body", new[] { Legs, Chest, Back, Glutes, Shoulders, Core, Arms });
        private static readonly Template UpperDay = new("upper body", new[] { Chest, Back, Shoulders, Arms, Chest, Back, Core });
        private static readonly Template LowerDay = new("lower body", new[] { Legs, Glutes, Legs, Core, Glutes, Legs });
        private static readonly Template PushDay = new("push", new[] { Chest, Shoulders, Arms, Chest, Shoulders, Core });
        private static readonly Template PullDay = new("pull", new[] { Back, Arms, Back, Shoulders, Core, Arms });
        private static readonly Template LegDay = new("legs", new[] { Legs, Glutes, Legs, Core, Glutes, Legs });

        public static decimal EstimateCalories(decimal met, decimal weightKg, int minutes) =>
            Math.Round(met * weightKg * minutes / 60m);

        /// <summary>
        /// Training days: the preferred days (spread out if there are more than needed),
        /// topped up from a default pattern that leaves rest days in between.
        /// </summary>
        public static IReadOnlyList<DayOfWeek> ChooseDays(int sessions, IReadOnlyCollection<DayOfWeek> preferred)
        {
            sessions = Math.Clamp(sessions, 0, 7);
            if (sessions == 0) return Array.Empty<DayOfWeek>();

            var ordered = preferred.Distinct().OrderBy(MondayIndex).ToList();
            if (ordered.Count >= sessions)
                return Enumerable.Range(0, sessions).Select(i => ordered[i * ordered.Count / sessions]).ToList();

            var pattern = sessions switch
            {
                1 => new[] { DayOfWeek.Wednesday },
                2 => new[] { DayOfWeek.Monday, DayOfWeek.Thursday },
                3 => new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday },
                4 => new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Friday },
                5 => new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Friday, DayOfWeek.Saturday },
                6 => new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday },
                _ => Enum.GetValues<DayOfWeek>(),
            };
            foreach (var day in pattern.Concat(Enum.GetValues<DayOfWeek>().OrderBy(MondayIndex)))
            {
                if (ordered.Count >= sessions) break;
                if (!ordered.Contains(day)) ordered.Add(day);
            }
            return ordered.OrderBy(MondayIndex).ToList();
        }

        public static GeneratedExercisePlan Generate(HealthProfile profile, IReadOnlyList<ExerciseDefinition> library, decimal weightKg)
        {
            var c = CultureInfo.CurrentCulture;
            var notes = new List<PlanNote>();
            var days = ChooseDays(profile.SessionsPerWeek, profile.PreferredDays);
            if (days.Count == 0)
            {
                notes.Add(PlanNote.Info("noTraining", "No training sessions planned. Add sessions per week to get an exercise plan."));
                return new GeneratedExercisePlan(Array.Empty<ProposedSession>(), notes);
            }

            // What the user can and wants to do.
            var excluded = profile.ExcludedExerciseIds.ToHashSet();
            var usable = library.Where(x => x.SuitsUser(profile.Equipment, profile.Limitations) && !excluded.Contains(x.Id)).ToList();
            var leftOut = library.Count(x => x.Category != ExerciseCategory.Mobility) - usable.Count(x => x.Category != ExerciseCategory.Mobility);
            if (leftOut > 0)
            {
                var reasons = new List<string>();
                if (library.Any(x => (x.Equipment & ~profile.Equipment) != 0)) reasons.Add("they need equipment you don't have");
                if (profile.Limitations != Limitations.None) reasons.Add($"they're hard on {Describe(profile.Limitations)}");
                if (excluded.Count > 0) reasons.Add("you excluded them");
                var because = reasons.Count == 0 ? string.Empty
                    : ": " + (reasons.Count == 1 ? reasons[0] : $"{string.Join(", ", reasons.Take(reasons.Count - 1))} or {reasons[^1]}");
                notes.Add(PlanNote.Info("filtered", $"{leftOut} exercise{(leftOut == 1 ? "" : "s")} left out{because}."));
            }

            var goals = profile.TrainingGoals == TrainingGoals.None ? TrainingGoals.BodyComposition : profile.TrainingGoals;
            var buildingMuscle = goals.HasFlag(TrainingGoals.MuscleMass);
            var (sets, maxSets, slotCap, fullBodyUpTo) = profile.Experience switch
            {
                ExperienceLevel.Beginner => (2, 3, 4, 4),
                ExperienceLevel.Advanced => (4, 5, 7, 3),
                _ => (3, 4, 6, 3),
            };
            var perSet = profile.Style == SessionStyle.Intense ? IntenseMinutesPerSet : MinutesPerSet;
            var progression = Settings(profile.Progression);

            // Session structure: warm-up and cool-down come out of the session time.
            var warmUp = profile.IncludeWarmUp ? usable.FirstOrDefault(x => x.Id == BuiltInExercises.WarmUp) : null;
            var coolDown = profile.IncludeCoolDown ? usable.FirstOrDefault(x => x.Id == BuiltInExercises.CoolDown) : null;
            var warmUpMinutes = warmUp == null ? 0 : profile.Experience == ExperienceLevel.Beginner ? 10 : warmUp.DefaultMinutes ?? 5;
            var coolDownMinutes = coolDown?.DefaultMinutes ?? 0;
            var available = Math.Max(10, profile.MinutesPerSession - warmUpMinutes - coolDownMinutes);
            notes.Add(PlanNote.Info("structure", warmUpMinutes + coolDownMinutes > 0
                ? $"Each session: {Join(warmUpMinutes > 0 ? $"{warmUpMinutes} min warm-up" : null, $"{available} min training", coolDownMinutes > 0 ? $"{coolDownMinutes} min cool-down" : null)}."
                : $"Each session: {available} min training, no warm-up or cool-down."));

            // Split the sessions between strength, cardio and mobility by goal weight.
            // Fat loss leans on strength (keeps muscle in a deficit) with some cardio; toning and posture are strength work.
            var toning = goals.HasFlag(TrainingGoals.Toning);
            var posture = goals.HasFlag(TrainingGoals.Posture);
            var flexibility = goals.HasFlag(TrainingGoals.Flexibility);
            var strengthWeight = (buildingMuscle ? 2 : 0) + (goals.HasFlag(TrainingGoals.BodyComposition) ? 2 : 0) + (toning ? 2 : 0) + (posture ? 1 : 0);
            var cardioWeight = (goals.HasFlag(TrainingGoals.Stamina) ? 2 : 0) + (goals.HasFlag(TrainingGoals.BodyComposition) ? 1 : 0);
            var mobilityWeight = flexibility ? 2 : 0;
            var total = days.Count;
            var (mobilityCount, cardioCount) = SplitSessions(total, strengthWeight, cardioWeight, mobilityWeight);
            var strengthCount = total - cardioCount - mobilityCount;
            var isMobility = Spread(total, mobilityCount);
            var rest = Enumerable.Range(0, total).Where(i => !isMobility[i]).ToList();
            var cardioAmongRest = Spread(rest.Count, cardioCount);
            var isCardio = Enumerable.Range(0, total).Select(i => !isMobility[i] && cardioAmongRest[rest.IndexOf(i)]).ToList();

            var templates = strengthCount <= fullBodyUpTo
                ? new[] { FullBodyDay }
                : strengthCount == 4 || (strengthCount >= 5 && profile.Experience == ExperienceLevel.Beginner)
                    ? new[] { UpperDay, LowerDay }
                    : new[] { PushDay, PullDay, LegDay };
            if (strengthCount > 0)
                notes.Add(PlanNote.Info("split", templates.Length == 1
                    ? $"{strengthCount} full-body strength session{(strengthCount == 1 ? "" : "s")} a week, {sets} sets per exercise{(profile.Style == SessionStyle.Intense ? " with short rests" : "")}."
                    : $"{strengthCount} strength sessions a week, split {string.Join(" / ", templates.Select(t => t.Name))}, {sets} sets per exercise."));
            if (cardioCount > 0)
                notes.Add(PlanNote.Info("cardio", $"{cardioCount} cardio session{(cardioCount == 1 ? "" : "s")} a week{profile.Style switch
                {
                    SessionStyle.Steady => ", steady pace",
                    SessionStyle.Intense => ", as intervals",
                    _ => ", alternating steady and intervals",
                }}."));

            var strength = usable.Where(x => x.Category == ExerciseCategory.Strength).ToList();
            var cardio = usable.Where(x => x.Category == ExerciseCategory.Cardio).ToList();
            // Favourites of the right kind (steady or intervals) take turns; otherwise the first three of that kind.
            List<ExerciseDefinition> Rotation(bool intervals)
            {
                var ofKind = cardio.Where(x => x.IsIntervals == intervals).ToList();
                if (ofKind.Count == 0) ofKind = cardio;
                var favourites = ofKind.Where(x => x.IsFavourite).ToList();
                return favourites.Count > 0 ? favourites : ofKind.Take(3).ToList();
            }
            var steadyRotation = Rotation(intervals: false);
            var intervalRotation = Rotation(intervals: true);

            // Mobility: whole routines (yoga, pilates…) and single stretches for one area.
            var stretchAreas = profile.FlexibilityAreas == MobilityAreas.None ? MobilityAreas.All : profile.FlexibilityAreas;
            var areaOrder = Enum.GetValues<MobilityAreas>().Where(a => a is not (MobilityAreas.None or MobilityAreas.All) && stretchAreas.HasFlag(a)).ToList();
            var stretches = usable.Where(IsStretch).ToList();
            var routines = usable.Where(x => x.Category == ExerciseCategory.Mobility && !IsStretch(x) && x.Id != BuiltInExercises.WarmUp && x.Id != BuiltInExercises.CoolDown).ToList();
            var favouriteRoutines = routines.Where(x => x.IsFavourite).ToList();
            if (mobilityCount > 0)
                notes.Add(PlanNote.Info("mobility", $"{mobilityCount} mobility session{(mobilityCount == 1 ? "" : "s")} a week for {DescribeAreas(stretchAreas)}{(strengthCount > 0 ? ", plus stretches for them after strength training" : "")}."));

            var picks = new Dictionary<Guid, (ExerciseDefinition Exercise, SortedSet<DayOfWeek> Days, string Reason)>();
            var order = new List<Guid>();
            var shaping = new HashSet<Guid>();
            void Add(ExerciseDefinition exercise, DayOfWeek day, string reason)
            {
                if (!picks.TryGetValue(exercise.Id, out var pick))
                {
                    pick = (exercise, new SortedSet<DayOfWeek>(Comparer<DayOfWeek>.Create((a, b) => MondayIndex(a).CompareTo(MondayIndex(b)))), reason);
                    picks[exercise.Id] = pick;
                    order.Add(exercise.Id);
                }
                pick.Days.Add(day);
            }

            // Stretches for the chosen areas take turns, so each area comes up before any repeats.
            var stretchTurn = 0;
            List<(ExerciseDefinition Exercise, MobilityAreas Area)> NextStretches(int count, HashSet<Guid> usedToday)
            {
                var result = new List<(ExerciseDefinition, MobilityAreas)>();
                for (var tries = 0; result.Count < count && tries < (count + 1) * areaOrder.Count; tries++)
                {
                    var area = areaOrder[stretchTurn++ % areaOrder.Count];
                    var stretch = stretches
                        .Where(x => x.StretchesAny(area) && !usedToday.Contains(x.Id))
                        .OrderByDescending(x => x.IsFavourite)
                        // Least used so far, so the week has variety.
                        .ThenBy(x => picks.TryGetValue(x.Id, out var p) ? p.Days.Count : 0)
                        .FirstOrDefault();
                    if (stretch == null) continue;
                    usedToday.Add(stretch.Id);
                    result.Add((stretch, area));
                }
                return result;
            }

            // Stretches after strength training take time from it.
            var stretchesAfterStrength = flexibility && areaOrder.Count > 0 && stretches.Count > 0 ? 2 : 0;
            var strengthMinutes = Math.Max(10, available - stretchesAfterStrength * StretchMinutes);
            var slotsPerSession = Math.Clamp(strengthMinutes / (sets * perSet), Math.Min(3, slotCap), slotCap);
            var focus = Enum.GetValues<MuscleGroups>().Where(g => g is not (None or FullBody) && profile.FocusAreas.HasFlag(g)).ToList();
            if (toning && focus.Count > 0)
                notes.Add(PlanNote.Info("shape", $"Shaping {string.Join(", ", focus.Select(Name))}: up to two exercises for each on every strength day, 12–15 reps."));
            if (posture)
                notes.Add(PlanNote.Info("posture", "Posture: every strength day starts with upper-back or core work."));
            var unfilled = new SortedSet<string>();
            int strengthIndex = 0, cardioIndex = 0, mobilityIndex = 0;

            for (var i = 0; i < total; i++)
            {
                var day = days[i];
                if (isMobility[i])
                {
                    // Favourite routines take turns; otherwise a stretch flow, alternating with yoga (pilates for posture).
                    var routine = favouriteRoutines.Count > 0 ? favouriteRoutines[mobilityIndex % favouriteRoutines.Count]
                        : mobilityIndex % 2 == 1 || stretches.Count == 0
                            ? routines.FirstOrDefault(x => x.Id == (posture ? BuiltInExercises.Pilates : BuiltInExercises.Yoga)) ?? routines.FirstOrDefault()
                            : null;
                    mobilityIndex++;
                    if (routine != null)
                    {
                        Add(routine, day, routine.IsFavourite ? "Favourite · mobility" : "Mobility session");
                        continue;
                    }
                    // Mobility days have no warm-up or cool-down: the whole session is stretching.
                    var flow = NextStretches(Math.Clamp(profile.MinutesPerSession / StretchMinutes, 3, 8), new HashSet<Guid>());
                    if (flow.Count == 0) { unfilled.Add("mobility"); continue; }
                    foreach (var (stretch, area) in flow) Add(stretch, day, $"Stretch · {AreaName(area)}");
                    continue;
                }
                if (isCardio[i])
                {
                    var intervals = profile.Style switch
                    {
                        SessionStyle.Intense => true,
                        SessionStyle.Steady => false,
                        _ => cardioIndex % 2 == 1,
                    };
                    var rotation = intervals ? intervalRotation : steadyRotation;
                    if (rotation.Count == 0) { unfilled.Add("cardio"); continue; }
                    var exercise = rotation[cardioIndex++ % rotation.Count];
                    Add(exercise, day, exercise.IsFavourite ? "Favourite · cardio"
                        : exercise.IsIntervals ? "Intervals" : goals.HasFlag(TrainingGoals.Stamina) ? "Builds stamina" : "Cardio for fat loss");
                    continue;
                }

                var template = templates[strengthIndex++ % templates.Length];
                var usedToday = new HashSet<Guid>();
                var filledGroups = new HashSet<MuscleGroups>();
                var missedGroups = new HashSet<MuscleGroups>();

                // Posture work first: upper back and rear shoulders, or core stability.
                if (posture)
                {
                    var postureWork = strength
                        .Where(x => x.IsPosture)
                        .OrderByDescending(x => x.IsFavourite)
                        .ThenBy(x => picks.TryGetValue(x.Id, out var p) ? p.Days.Count : 0)
                        .FirstOrDefault();
                    if (postureWork != null)
                    {
                        usedToday.Add(postureWork.Id);
                        Add(postureWork, day, postureWork.IsFavourite ? "Favourite · posture" : "Posture");
                    }
                    else unfilled.Add("posture");
                }

                // Focus areas first (twice when shaping them), then the day's own order. A slot nothing fits passes
                // to the next area, so the session still gets its full number of exercises.
                var focusToday = focus.Where(g => toning || template.Slots.Contains(g)).ToList();
                var candidates = (toning ? focusToday.Concat(focusToday) : focusToday).Concat(template.Slots).ToList();
                foreach (var group in candidates)
                {
                    if (usedToday.Count >= slotsPerSession) break;
                    var choice = strength
                        .Where(x => x.Works(group) && !usedToday.Contains(x.Id))
                        .OrderByDescending(x => x.IsFavourite && !picks.ContainsKey(x.Id))
                        .ThenByDescending(x => x.IsFavourite)
                        // Shaping: the exercise that works the area most directly; otherwise compound moves first.
                        .ThenBy(x => toning && focus.Contains(group) ? System.Numerics.BitOperations.PopCount((uint)(x.MuscleGroups & ~FullBody)) : 0)
                        .ThenByDescending(x => System.Numerics.BitOperations.PopCount((uint)(x.MuscleGroups & ~FullBody)))
                        .FirstOrDefault();
                    if (choice == null) { missedGroups.Add(group); continue; }
                    usedToday.Add(choice.Id);
                    filledGroups.Add(group);
                    var shapingThis = toning && focus.Contains(group);
                    if (shapingThis) shaping.Add(choice.Id);
                    var reason = choice.IsFavourite ? $"Favourite · {Name(group)}"
                        : shapingThis ? $"Shape · {Name(group)}"
                        : focus.Contains(group) ? $"Focus · {Name(group)}" : $"{Name(group)} · {template.Name} day";
                    Add(choice, day, reason);
                }
                // Only areas that got nothing at all this session are worth a warning.
                foreach (var group in missedGroups.Where(g => !filledGroups.Contains(g))) unfilled.Add(Name(group));

                foreach (var (stretch, area) in NextStretches(stretchesAfterStrength, usedToday))
                    Add(stretch, day, $"Stretch · {AreaName(area)}");
            }
            if (unfilled.Count > 0)
                notes.Add(PlanNote.Warning("unfilled", $"No suitable exercise for: {string.Join(", ", unfilled)}. Add equipment, relax a limitation or add your own exercise."));

            // Without mobility sessions, favourite mobility work goes on a rest day (or the last training day if there is none).
            if (mobilityCount == 0)
            {
                var restDays = Enum.GetValues<DayOfWeek>().Where(d => !days.Contains(d)).OrderBy(MondayIndex).ToList();
                var mobility = usable.Where(x => x.Category == ExerciseCategory.Mobility && x.IsFavourite && x.Id != BuiltInExercises.WarmUp && x.Id != BuiltInExercises.CoolDown).ToList();
                for (var i = 0; i < mobility.Count; i++)
                    Add(mobility[i], restDays.Count > 0 ? restDays[i % restDays.Count] : days[^1], "Favourite · recovery");
            }

            var unused = usable.Where(x => x.IsFavourite && !picks.ContainsKey(x.Id) && x.Id != BuiltInExercises.WarmUp && x.Id != BuiltInExercises.CoolDown).Select(x => x.Name).ToList();
            if (unused.Count > 0)
                notes.Add(PlanNote.Info("unusedFavourites", $"Not in this plan: {string.Join(", ", unused)}. Add more sessions or a matching focus area to include {(unused.Count == 1 ? "it" : "them")}."));

            // Warm-up and cool-down frame strength and cardio days; mobility days are gentle already.
            var workoutDays = days.Where((_, i) => !isMobility[i]).ToList();
            var sessions = new List<ProposedSession>();
            if (warmUp != null && workoutDays.Count > 0)
                sessions.Add(Session(warmUp, workoutDays, null, null, warmUpMinutes, "Every training day", null));

            foreach (var id in order)
            {
                var (exercise, exerciseDays, reason) = picks[id];
                int? exerciseSets = null, reps = null;
                int minutes;
                ProposedProgression? plan = null;
                if (exercise.Category == ExerciseCategory.Strength)
                {
                    exerciseSets = sets;
                    // Higher reps for conditioning, except for hard low-rep moves (pull-ups, dips…).
                    // Shaping an area: 12–15 reps.
                    reps = exercise.DefaultReps is { } r ? ((buildingMuscle && !shaping.Contains(id)) || r < 10 ? r : Math.Max(r, 12)) : null;
                    minutes = exercise.DefaultMinutes ?? sets * perSet;
                    if (progression != null)
                        plan = reps is { } baseReps
                            ? new ProposedProgression(progression.RepsPerWeek, 0, baseReps + RepRange, maxSets, null)
                            : new ProposedProgression(0, progression.DurationPercentPerWeek, null, null, minutes * 2);
                }
                else if (exercise.Category == ExerciseCategory.Cardio)
                {
                    // Intervals keep their own short length; beginners start steady cardio at up to 20 min and build up.
                    minutes = exercise.IsIntervals && exercise.DefaultMinutes is { } d
                        ? Math.Min(d, available)
                        : profile.Experience == ExperienceLevel.Beginner && progression != null ? Math.Min(available, 20) : available;
                    if (progression != null)
                        plan = new ProposedProgression(0, progression.DurationPercentPerWeek, null, null,
                            Math.Min(120, Math.Max(available, (int)Math.Round(minutes * 1.5m))));
                }
                else
                {
                    // Single stretches keep their few minutes; a routine on a mobility day fills the session.
                    minutes = IsStretch(exercise) ? exercise.DefaultMinutes ?? StretchMinutes
                        : mobilityCount > 0 ? profile.MinutesPerSession
                        : exercise.DefaultMinutes ?? 30;
                }
                sessions.Add(Session(exercise, exerciseDays.ToList(), exerciseSets, reps, minutes, reason, plan));
            }

            if (coolDown != null && workoutDays.Count > 0)
                sessions.Add(Session(coolDown, workoutDays, null, null, coolDownMinutes, "Every training day", null));

            notes.Add(PlanNote.Info("progression", DescribeProgression(profile.Progression)));
            notes.Add(PlanNote.Info("days", $"Training days: {string.Join(", ", days.Select(d => c.DateTimeFormat.GetAbbreviatedDayName(d)))}."));
            return new GeneratedExercisePlan(sessions, notes);

            ProposedSession Session(ExerciseDefinition exercise, IReadOnlyList<DayOfWeek> sessionDays, int? s, int? r, int minutes, string reason, ProposedProgression? p) =>
                new(exercise.Id, exercise.Name, exercise.Category, sessionDays, s, r, minutes, EstimateCalories(exercise.Met, weightKg, minutes), reason, p);
        }

        /// <summary>Minutes per single stretch.</summary>
        public const int StretchMinutes = 5;

        /// <summary>A short stretch for one area (as opposed to a whole routine such as yoga).</summary>
        public static bool IsStretch(ExerciseDefinition x) =>
            x.Category == ExerciseCategory.Mobility && x.Stretches != MobilityAreas.None && (x.DefaultMinutes ?? 30) <= 10
            && x.Id != BuiltInExercises.WarmUp && x.Id != BuiltInExercises.CoolDown;

        /// <summary>
        /// How many of <paramref name="total"/> sessions are mobility and cardio (the rest strength), by goal weight.
        /// Every kind with a weight gets at least one session when there are enough sessions for all of them.
        /// </summary>
        public static (int Mobility, int Cardio) SplitSessions(int total, int strengthWeight, int cardioWeight, int mobilityWeight)
        {
            var all = strengthWeight + cardioWeight + mobilityWeight;
            if (total <= 0 || all == 0) return (0, 0);
            var kinds = new[] { strengthWeight, cardioWeight, mobilityWeight }.Count(w => w > 0);

            var mobility = (int)Math.Round((double)total * mobilityWeight / all, MidpointRounding.AwayFromZero);
            if (mobilityWeight > 0 && total >= kinds) mobility = Math.Clamp(mobility, 1, total - (kinds - 1));
            var rest = total - mobility;
            var restWeight = strengthWeight + cardioWeight;
            var cardio = restWeight == 0 ? 0 : (int)Math.Round((double)rest * cardioWeight / restWeight, MidpointRounding.AwayFromZero);
            if (rest >= 2 && strengthWeight > 0 && cardioWeight > 0)
                cardio = Math.Clamp(cardio, 1, rest - 1);
            return (mobility, cardio);
        }

        /// <summary><paramref name="count"/> of <paramref name="total"/> slots, spread evenly.</summary>
        private static List<bool> Spread(int total, int count) =>
            Enumerable.Range(0, total).Select(i => (i + 1) * count / total > i * count / total).ToList();

        private static string AreaName(MobilityAreas area) => area switch
        {
            MobilityAreas.Spine => "upper back",
            MobilityAreas.AnklesCalves => "ankles and calves",
            _ => area.ToString().ToLowerInvariant(),
        };

        private static string DescribeAreas(MobilityAreas areas)
        {
            if (areas == MobilityAreas.All) return "the whole body";
            var names = Enum.GetValues<MobilityAreas>().Where(a => a is not (MobilityAreas.None or MobilityAreas.All) && areas.HasFlag(a)).Select(AreaName).ToList();
            return names.Count == 1 ? names[0] : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";
        }

        private static int MondayIndex(DayOfWeek day) => ((int)day + 6) % 7;

        private static string Join(params string?[] parts) => string.Join(", ", parts.Where(x => x != null));

        private static string Name(MuscleGroups group) => group switch
        {
            FullBody => "full body",
            _ => group.ToString().ToLowerInvariant(),
        };

        private static string Describe(Limitations limitations)
        {
            var parts = new List<string>();
            if (limitations.HasFlag(Limitations.Knees)) parts.Add("your knees");
            if (limitations.HasFlag(Limitations.LowerBack)) parts.Add("your lower back");
            if (limitations.HasFlag(Limitations.Shoulders)) parts.Add("your shoulders");
            if (limitations.HasFlag(Limitations.Wrists)) parts.Add("your wrists");
            if (limitations.HasFlag(Limitations.HighImpact)) parts.Add("high-impact");
            return parts.Count == 0 ? "joints you want to spare" : string.Join(", ", parts);
        }
    }
}
