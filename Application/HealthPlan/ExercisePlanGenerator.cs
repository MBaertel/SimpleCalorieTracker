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

            // Split the sessions between strength and cardio by goal weight.
            // Body composition leans on strength (keeps muscle in a deficit) with some cardio.
            var strengthWeight = (buildingMuscle ? 2 : 0) + (goals.HasFlag(TrainingGoals.BodyComposition) ? 2 : 0);
            var cardioWeight = (goals.HasFlag(TrainingGoals.Stamina) ? 2 : 0) + (goals.HasFlag(TrainingGoals.BodyComposition) ? 1 : 0);
            var total = days.Count;
            var cardioCount = (int)Math.Round((double)total * cardioWeight / (strengthWeight + cardioWeight), MidpointRounding.AwayFromZero);
            if (total >= 2 && strengthWeight > 0 && cardioWeight > 0)
                cardioCount = Math.Clamp(cardioCount, 1, total - 1);
            var strengthCount = total - cardioCount;
            var isCardio = Enumerable.Range(0, total).Select(i => (i + 1) * cardioCount / total > i * cardioCount / total).ToList();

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

            var picks = new Dictionary<Guid, (ExerciseDefinition Exercise, SortedSet<DayOfWeek> Days, string Reason)>();
            var order = new List<Guid>();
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

            var slotsPerSession = Math.Clamp(available / (sets * perSet), Math.Min(3, slotCap), slotCap);
            var focus = Enum.GetValues<MuscleGroups>().Where(g => g is not (None or FullBody) && profile.FocusAreas.HasFlag(g)).ToList();
            var unfilled = new SortedSet<string>();
            int strengthIndex = 0, cardioIndex = 0;

            for (var i = 0; i < total; i++)
            {
                var day = days[i];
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
                // Focus areas first, then the day's own order. A slot nothing fits passes to the next area,
                // so the session still gets its full number of exercises.
                var candidates = focus.Where(g => template.Slots.Contains(g)).Concat(template.Slots).ToList();
                var usedToday = new HashSet<Guid>();
                var filledGroups = new HashSet<MuscleGroups>();
                var missedGroups = new HashSet<MuscleGroups>();
                foreach (var group in candidates)
                {
                    if (usedToday.Count >= slotsPerSession) break;
                    var choice = strength
                        .Where(x => x.Works(group) && !usedToday.Contains(x.Id))
                        .OrderByDescending(x => x.IsFavourite && !picks.ContainsKey(x.Id))
                        .ThenByDescending(x => x.IsFavourite)
                        // Compound moves (more areas worked) before isolation work.
                        .ThenByDescending(x => System.Numerics.BitOperations.PopCount((uint)(x.MuscleGroups & ~FullBody)))
                        .FirstOrDefault();
                    if (choice == null) { missedGroups.Add(group); continue; }
                    usedToday.Add(choice.Id);
                    filledGroups.Add(group);
                    var reason = choice.IsFavourite ? $"Favourite · {Name(group)}" : focus.Contains(group) ? $"Focus · {Name(group)}" : $"{Name(group)} · {template.Name} day";
                    Add(choice, day, reason);
                }
                // Only areas that got nothing at all this session are worth a warning.
                foreach (var group in missedGroups.Where(g => !filledGroups.Contains(g))) unfilled.Add(Name(group));
            }
            if (unfilled.Count > 0)
                notes.Add(PlanNote.Warning("unfilled", $"No suitable exercise for: {string.Join(", ", unfilled)}. Add equipment, relax a limitation or add your own exercise."));

            // Favourite mobility work goes on a rest day (or the last training day if there is none).
            var restDays = Enum.GetValues<DayOfWeek>().Where(d => !days.Contains(d)).OrderBy(MondayIndex).ToList();
            var mobility = usable.Where(x => x.Category == ExerciseCategory.Mobility && x.IsFavourite && x.Id != BuiltInExercises.WarmUp && x.Id != BuiltInExercises.CoolDown).ToList();
            for (var i = 0; i < mobility.Count; i++)
                Add(mobility[i], restDays.Count > 0 ? restDays[i % restDays.Count] : days[^1], "Favourite · recovery");

            var unused = usable.Where(x => x.IsFavourite && !picks.ContainsKey(x.Id) && x.Id != BuiltInExercises.WarmUp && x.Id != BuiltInExercises.CoolDown).Select(x => x.Name).ToList();
            if (unused.Count > 0)
                notes.Add(PlanNote.Info("unusedFavourites", $"Not in this plan: {string.Join(", ", unused)}. Add more sessions or a matching focus area to include {(unused.Count == 1 ? "it" : "them")}."));

            var sessions = new List<ProposedSession>();
            if (warmUp != null)
                sessions.Add(Session(warmUp, days, null, null, warmUpMinutes, "Every training day", null));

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
                    reps = exercise.DefaultReps is { } r ? (buildingMuscle || r < 10 ? r : Math.Max(r, 12)) : null;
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
                    minutes = exercise.DefaultMinutes ?? 30;
                }
                sessions.Add(Session(exercise, exerciseDays.ToList(), exerciseSets, reps, minutes, reason, plan));
            }

            if (coolDown != null)
                sessions.Add(Session(coolDown, days, null, null, coolDownMinutes, "Every training day", null));

            notes.Add(PlanNote.Info("progression", DescribeProgression(profile.Progression)));
            notes.Add(PlanNote.Info("days", $"Training days: {string.Join(", ", days.Select(d => c.DateTimeFormat.GetAbbreviatedDayName(d)))}."));
            return new GeneratedExercisePlan(sessions, notes);

            ProposedSession Session(ExerciseDefinition exercise, IReadOnlyList<DayOfWeek> sessionDays, int? s, int? r, int minutes, string reason, ProposedProgression? p) =>
                new(exercise.Id, exercise.Name, exercise.Category, sessionDays, s, r, minutes, EstimateCalories(exercise.Met, weightKg, minutes), reason, p);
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
