using ApplicationLibrary.ExercisePlan;
using ApplicationLibrary.Persistence.Health;
using ApplicationLibrary.Persistence.Tracking;
using ApplicationServices.Utils;
using Domain.Health;
using Domain.Tracking;
using System.Globalization;

namespace ApplicationLibrary.HealthPlan
{
    /// <summary>One planned session in a check-in: how often it was done and how the user rated it.</summary>
    /// <param name="Session">The session as it is now (progression applied).</param>
    /// <param name="Ratings">The ratings given when logging it in this period, oldest first.</param>
    /// <param name="SuggestedRating">What the check-in starts with: the most common rating, or one from how often it was done.</param>
    /// <param name="FellShort">Unrated sessions where less than planned was done (these count as "couldn't finish").</param>
    /// <param name="DidMore">Unrated sessions where more than planned was done (these count as "too easy").</param>
    /// <param name="LastDone">The amounts entered the last time, e.g. "3 × 8 · 40 kg", if any were.</param>
    public sealed record CheckInItem(
        PlannedExercise Session,
        int Done,
        int Planned,
        IReadOnlyList<SessionRating> Ratings,
        SessionRating SuggestedRating,
        // Progresses by feedback, so the rating moves its level (otherwise only swaps apply).
        bool Adjustable,
        int FellShort = 0,
        int DidMore = 0,
        string? LastDone = null);

    /// <summary>A check-in over the sessions planned between <paramref name="From"/> and <paramref name="To"/> (inclusive; up to the day before the check-in).</summary>
    public sealed record CheckIn(DateTime From, DateTime To, bool IsDue, IReadOnlyList<CheckInItem> Items);

    public enum SwapKind
    {
        /// <summary>The same exercise, less of it.</summary>
        Shorter,
        /// <summary>A different, easier exercise for the same areas.</summary>
        Gentler,
    }

    /// <summary>A replacement for a session that was too hard; it keeps the session's days and id.</summary>
    public sealed record SwapOption(SwapKind Kind, string Label, string Reason, PlannedExercise Replacement);

    /// <param name="Swap">Index into <see cref="ITrainingCheckInService.GetSwapsAsync"/> for this session, or null to keep it.</param>
    public sealed record CheckInAnswer(Guid PlannedExerciseId, SessionRating Rating, int? Swap = null);

    /// <summary>What a check-in changed, one line per session, e.g. "Squat: one step up".</summary>
    public sealed record CheckInResult(IReadOnlyList<string> Changes);

    /// <summary>
    /// Feedback-driven progression: the user rates sessions when logging them, and every
    /// <see cref="HealthProfile.CheckInWeeks"/> weeks a check-in turns those ratings into the next level of each session.
    /// Too easy = two steps up, just right = one step, hard = stay, couldn't finish = one step back (a step is what the
    /// chosen rate adds in a week, times the weeks since the last check-in). Sessions rated hard or not finished can be
    /// swapped for a shorter version or a gentler exercise.
    /// </summary>
    public interface ITrainingCheckInService
    {
        /// <summary>
        /// The check-in for the period since the last one. With <paramref name="onlyIfDue"/>, null until it is due
        /// (and always null unless the plan progresses by feedback).
        /// </summary>
        Task<CheckIn?> GetCheckInAsync(bool onlyIfDue = true);

        /// <summary>Shorter versions of the session and gentler exercises for the same areas, shorter ones first.</summary>
        Task<IReadOnlyList<SwapOption>> GetSwapsAsync(Guid plannedExerciseId);

        /// <summary>Applies the ratings (and chosen swaps) and starts the next period.</summary>
        Task<CheckInResult> ApplyAsync(IReadOnlyList<CheckInAnswer> answers);
    }

    public sealed class TrainingCheckInService : ITrainingCheckInService
    {
        /// <summary>At most this many gentler exercises are suggested.</summary>
        public const int MaxGentlerSwaps = 3;

        private readonly IHealthPlanService _plan;
        private readonly IExercisePlanService _exercisePlan;
        private readonly IExerciseLibraryQueries _library;
        private readonly ITrackingQueries _tracking;
        private readonly TimeProvider _clock;

        public TrainingCheckInService(IHealthPlanService plan, IExercisePlanService exercisePlan, IExerciseLibraryQueries library,
            ITrackingQueries tracking, TimeProvider? clock = null)
        {
            _plan = plan;
            _exercisePlan = exercisePlan;
            _library = library;
            _tracking = tracking;
            _clock = clock ?? TimeProvider.System;
        }

        private DateTime Today => _clock.GetLocalNow().Date;

        /// <summary>Weekly steps a rating moves a session by, per week of the period.</summary>
        public static int StepsFor(SessionRating rating) => rating switch
        {
            SessionRating.TooEasy => 2,
            SessionRating.JustRight => 1,
            SessionRating.Hard => 0,
            _ => -1,
        };

        /// <summary>The day the next check-in is due, or null when the plan doesn't progress by feedback.</summary>
        public static DateTime? NextCheckIn(HealthProfile profile) =>
            profile.ProgressionMode == ProgressionMode.Feedback && profile.Progression != ProgressionRate.Off
                && (profile.LastCheckInOn ?? profile.PlanStartedOn) is { } since
                ? since.Date.AddDays(7 * Math.Clamp(profile.CheckInWeeks, 1, 4))
                : null;

        public async Task<CheckIn?> GetCheckInAsync(bool onlyIfDue = true)
        {
            var profile = await _plan.GetProfileAsync();
            if (profile?.PlanStartedOn is not { } started) return null;
            var today = Today;
            var isDue = NextCheckIn(profile) is { } due && today >= due;
            if (onlyIfDue && !isDue) return null;

            // The period ends yesterday: today belongs to the next one (it starts on the check-in day).
            var from = (profile.LastCheckInOn ?? started).Date;
            var to = today > from ? today.AddDays(-1) : from;
            var plan = (await _exercisePlan.GetPlanAsync()).Where(IsCheckedIn).ToList();
            var entries = (await _tracking.GetEntries(from.StartOfDay(), to.EndOfDay())).OfType<ExcersizeEntry>()
                .Where(x => x.PlannedExerciseId != null)
                .OrderBy(x => x.Timestamp)
                .ToList();

            var items = new List<CheckInItem>();
            foreach (var session in plan)
            {
                var planned = 0;
                for (var day = from; day <= to; day = day.AddDays(1))
                    if (session.IsPlannedOn(day)) planned++;
                var logged = entries.Where(x => x.PlannedExerciseId == session.Id).ToList();
                var done = logged.Select(x => x.Timestamp.Date).Distinct().Count();
                if (planned == 0 && done == 0) continue;
                var ratings = logged.Where(x => x.Rating != null).Select(x => x.Rating!.Value).ToList();
                // Amounts entered without a rating say how it went too: less than planned, or more.
                var compared = logged.Where(x => x.Rating == null).Select(x => Compare(session, x)).ToList();
                int short_ = compared.Count(x => x < 0), more = compared.Count(x => x > 0);
                var inferred = ratings
                    .Concat(Enumerable.Repeat(SessionRating.CouldNotFinish, short_))
                    .Concat(Enumerable.Repeat(SessionRating.TooEasy, more))
                    .ToList();
                var last = logged.LastOrDefault(x => x.Result != null || (session.Sets == null && x.DurationMinutes != null && Compare(session, x) != 0));
                items.Add(new CheckInItem(session.AsOf(today), done, planned, ratings, Suggest(inferred, done, planned),
                    session.Progression?.ByFeedback == true, short_, more, last == null ? null : DoneDetail(last)));
            }
            if (onlyIfDue && items.Count == 0) return null;
            return new CheckIn(from, to, isDue, items);
        }

        /// <summary>
        /// The most common rating (the harder one on a tie). Without ratings: just right when it was done at least
        /// half the time, otherwise hard, which keeps the level: missed sessions aren't a reason to step up or back.
        /// </summary>
        public static SessionRating Suggest(IReadOnlyList<SessionRating> ratings, int done, int planned)
        {
            if (ratings.Count > 0)
                return ratings.GroupBy(x => x).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).First().Key;
            return planned > 0 && done * 2 < planned ? SessionRating.Hard : SessionRating.JustRight;
        }

        public async Task<IReadOnlyList<SwapOption>> GetSwapsAsync(Guid plannedExerciseId)
        {
            var plan = await _exercisePlan.GetPlanAsync();
            var session = plan.FirstOrDefault(x => x.Id == plannedExerciseId)
                ?? throw new ArgumentException("There is no such session in the plan.", nameof(plannedExerciseId));
            var profile = await _plan.GetProfileAsync() ?? new HealthProfile();
            var weight = await _plan.GetCurrentWeightAsync();
            var library = await _library.GetAll();
            var today = Today;
            var now = session.AsOf(today);
            var exercise = session.ExerciseId is { } id ? library.FirstOrDefault(x => x.Id == id) : null;

            var swaps = new List<SwapOption>();
            swaps.AddRange(Shorter(session, now, today));

            // Gentler: the same kind of exercise for the same areas, lower intensity, that suits the user and isn't planned yet.
            var inPlan = plan.Select(x => x.ExerciseId).OfType<Guid>().ToHashSet();
            var excluded = profile.ExcludedExerciseIds.ToHashSet();
            var category = exercise?.Category ?? (now.Sets != null ? ExerciseCategory.Strength : ExerciseCategory.Cardio);
            var met = exercise?.Met ?? ExerciseDefinition.DefaultMet(category);
            var gentler = library
                .Where(x => x.Category == category && !inPlan.Contains(x.Id) && !excluded.Contains(x.Id)
                    && x.Id != BuiltInExercises.WarmUp && x.Id != BuiltInExercises.CoolDown
                    && x.SuitsUser(profile.Equipment, profile.Limitations) && x.Met < met
                    && ExercisePlanGenerator.IsStretch(x) == (exercise != null && ExercisePlanGenerator.IsStretch(exercise)))
                .Select(x => (Exercise: x, Overlap: Overlap(exercise, x)))
                .Where(x => exercise == null || x.Overlap > 0 || category == ExerciseCategory.Cardio)
                // Intervals are not gentler than steady work.
                .Where(x => !x.Exercise.IsIntervals || exercise?.IsIntervals == true)
                .OrderByDescending(x => x.Overlap)
                .ThenByDescending(x => x.Exercise.IsFavourite)
                // Closest in intensity first: a step down, not a leap.
                .ThenByDescending(x => x.Exercise.Met)
                .Take(MaxGentlerSwaps)
                .Select(x => x.Exercise);
            foreach (var easier in gentler)
            {
                var replacement = Replace(session, now, easier, weight, today);
                swaps.Add(new SwapOption(SwapKind.Gentler, $"{easier.Name} · {Detail(replacement)}",
                    exercise != null && Overlap(exercise, easier) > 0 ? $"Easier, works {SharedAreas(exercise, easier)} too" : "Easier",
                    replacement));
            }
            return swaps;
        }

        public async Task<CheckInResult> ApplyAsync(IReadOnlyList<CheckInAnswer> answers)
        {
            var profile = await _plan.GetProfileAsync() ?? throw new InvalidOperationException("There is no plan to check in on.");
            var today = Today;
            var since = (profile.LastCheckInOn ?? profile.PlanStartedOn ?? today).Date;
            var weeks = Math.Max(1, (int)Math.Round((today - since).TotalDays / 7));
            var plan = await _exercisePlan.GetPlanAsync();
            var changes = new List<string>();

            foreach (var answer in answers)
            {
                var session = plan.FirstOrDefault(x => x.Id == answer.PlannedExerciseId);
                if (session == null) continue;

                if (answer.Swap is { } index)
                {
                    var swaps = await GetSwapsAsync(session.Id);
                    if (index < 0 || index >= swaps.Count) throw new ArgumentOutOfRangeException(nameof(answers), $"There is no swap {index} for {session.Name}.");
                    await _exercisePlan.SaveAsync(swaps[index].Replacement);
                    changes.Add($"{session.Name}: swapped for {swaps[index].Label}");
                    continue;
                }

                if (session.Progression is not { ByFeedback: true } p)
                {
                    continue;
                }
                var level = Math.Max(0, p.Level + StepsFor(answer.Rating) * weeks);
                if (level == p.Level) { changes.Add($"{session.Name}: stays the same"); continue; }
                session.Progression = p with { Level = level };
                await _exercisePlan.SaveAsync(session);
                var now = session.AsOf(today);
                changes.Add($"{session.Name}: {(level > p.Level ? "harder" : "easier")}, now {Detail(now)}");
            }

            profile.LastCheckInOn = today;
            await _plan.SaveProfileAsync(profile);
            return new CheckInResult(changes);
        }

        /// <summary>Less than planned that day (-1), as planned or not entered (0), or more (1).</summary>
        private static int Compare(PlannedExercise session, ExcersizeEntry entry)
        {
            var planned = session.AsOf(entry.Timestamp.Date);
            if (planned.Sets != null) return entry.Result?.CompareTo(planned) ?? 0;
            return entry.DurationMinutes is { } minutes && planned.DurationMinutes is { } goal ? Math.Sign(minutes - goal) : 0;
        }

        /// <summary>What a logged session did: "3 × 8 · 40 kg", "25 min".</summary>
        public static string DoneDetail(ExcersizeEntry entry)
        {
            var amounts = new PlannedExercise(Guid.Empty, entry.Name, Array.Empty<DayOfWeek>())
            {
                Sets = entry.Sets, Reps = entry.Reps, WeightKg = entry.WeightKg,
                DurationMinutes = entry.Sets == null ? entry.DurationMinutes : null,
            };
            return Detail(amounts);
        }

        /// <summary>Warm-up and cool-down aren't rated.</summary>
        private static bool IsCheckedIn(PlannedExercise x) => x.ExerciseId != BuiltInExercises.WarmUp && x.ExerciseId != BuiltInExercises.CoolDown;

        /// <summary>One or two sets fewer, or a quarter and a half shorter; the new amounts become the starting level.</summary>
        private static IEnumerable<SwapOption> Shorter(PlannedExercise session, PlannedExercise now, DateTime today)
        {
            if (now.Sets is { } sets && sets > 1)
            {
                foreach (var fewer in new[] { 1, 2 }.Where(f => sets - f >= 1).Take(sets > 2 ? 2 : 1))
                {
                    var replacement = Restart(session, now, today, s => s.Sets = sets - fewer);
                    yield return new SwapOption(SwapKind.Shorter, $"{now.Name} · {Detail(replacement)}",
                        fewer == 1 ? "One set fewer" : "Two sets fewer", replacement);
                }
            }
            else if (now.Sets == null && now.DurationMinutes is { } minutes && minutes > 10)
            {
                foreach (var share in new[] { 0.75m, 0.5m })
                {
                    var shorter = Math.Max(10, (int)Math.Round(minutes * share / 5m) * 5);
                    if (shorter >= minutes) continue;
                    var replacement = Restart(session, now, today, s => s.DurationMinutes = shorter);
                    yield return new SwapOption(SwapKind.Shorter, $"{now.Name} · {Detail(replacement)}",
                        share == 0.75m ? "A quarter shorter" : "Half as long", replacement);
                }
            }
        }

        /// <summary>The session at its current amounts, changed by <paramref name="change"/>, as the new starting level.</summary>
        private static PlannedExercise Restart(PlannedExercise session, PlannedExercise now, DateTime today, Action<PlannedExercise> change)
        {
            var copy = Copy(session, now.Name, now.ExerciseId);
            copy.Sets = now.Sets;
            copy.Reps = now.Reps;
            copy.WeightKg = now.WeightKg;
            copy.DurationMinutes = now.DurationMinutes;
            copy.EstimatedCalories = now.EstimatedCalories;
            change(copy);
            // Calories follow the time spent; set-based minutes follow the sets.
            if (now.Sets is { } oldSets && oldSets > 0 && copy.Sets is { } newSets && now.DurationMinutes is { } setMinutes)
                copy.DurationMinutes = Math.Max(1, (int)Math.Round((decimal)setMinutes * newSets / oldSets));
            if (now.EstimatedCalories is { } kcal && now.DurationMinutes is { } before && before > 0 && copy.DurationMinutes is { } after)
                copy.EstimatedCalories = Math.Round(kcal * after / before);
            copy.Progression = Rebase(session.Progression, copy, today);
            return copy;
        }

        /// <summary>A different exercise on the same days, starting at its own defaults (sets and minutes kept where they fit).</summary>
        private static PlannedExercise Replace(PlannedExercise session, PlannedExercise now, ExerciseDefinition exercise, decimal? weightKg, DateTime today)
        {
            var copy = Copy(session, exercise.Name, exercise.Id);
            if (exercise.Category == ExerciseCategory.Strength)
            {
                copy.Sets = now.Sets ?? exercise.DefaultSets ?? 3;
                copy.Reps = exercise.DefaultReps;
                copy.DurationMinutes = exercise.DefaultMinutes ?? copy.Sets * ExercisePlanGenerator.MinutesPerSet;
            }
            else
            {
                copy.DurationMinutes = ExercisePlanGenerator.IsStretch(exercise)
                    ? exercise.DefaultMinutes ?? ExercisePlanGenerator.StretchMinutes
                    : now.DurationMinutes ?? exercise.DefaultMinutes ?? 30;
            }
            if (weightKg is { } kg && copy.DurationMinutes is { } minutes)
                copy.EstimatedCalories = ExercisePlanGenerator.EstimateCalories(exercise.Met, kg, minutes);
            copy.Progression = Rebase(session.Progression, copy, today);
            return copy;
        }

        private static PlannedExercise Copy(PlannedExercise session, string name, Guid? exerciseId) => new(session.Id, name, session.Days)
        {
            ExerciseId = exerciseId,
            IsGenerated = session.IsGenerated,
        };

        /// <summary>The same kind of progression, starting over from the new amounts.</summary>
        private static Progression? Rebase(Progression? old, PlannedExercise session, DateTime today)
        {
            if (old == null) return null;
            var maxReps = session.Reps is { } reps && old.MaxReps != null ? reps + ExercisePlanGenerator.RepRange : (int?)null;
            var maxMinutes = session.Reps == null && session.DurationMinutes is { } minutes && old.MaxMinutes != null
                ? Math.Max(minutes, old.MaxMinutes.Value)
                : (int?)null;
            return old with { StartsOn = today, Level = 0, MaxReps = maxReps, MaxMinutes = maxMinutes, MaxSets = session.Sets is { } s ? Math.Max(s, old.MaxSets ?? s) : old.MaxSets };
        }

        /// <summary>How much two exercises have in common: muscle groups for strength and cardio, stretched areas for mobility.</summary>
        private static int Overlap(ExerciseDefinition? a, ExerciseDefinition b) => a == null ? 0
            : a.Category == ExerciseCategory.Mobility
                ? System.Numerics.BitOperations.PopCount((uint)(a.Stretches & b.Stretches))
                : System.Numerics.BitOperations.PopCount((uint)(a.MuscleGroups & b.MuscleGroups & ~MuscleGroups.FullBody));

        private static string SharedAreas(ExerciseDefinition a, ExerciseDefinition b)
        {
            var names = a.Category == ExerciseCategory.Mobility
                ? Enum.GetValues<MobilityAreas>().Where(x => x is not (MobilityAreas.None or MobilityAreas.All) && (a.Stretches & b.Stretches).HasFlag(x)).Select(x => x.ToString().ToLowerInvariant())
                : Enum.GetValues<MuscleGroups>().Where(x => x is not (MuscleGroups.None or MuscleGroups.FullBody) && (a.MuscleGroups & b.MuscleGroups).HasFlag(x)).Select(x => x.ToString().ToLowerInvariant());
            return string.Join(", ", names);
        }

        /// <summary>"3 × 12 · 40 kg", "25 min".</summary>
        public static string Detail(PlannedExercise x)
        {
            var c = CultureInfo.CurrentCulture;
            if (x.Sets is { } sets)
            {
                var amount = x.Reps is { } reps ? $"{sets} × {reps}" : x.DurationMinutes is { } m ? $"{sets} × {m} min" : $"{sets} sets";
                return x.WeightKg is { } kg ? $"{amount} · {kg.ToString("0.#", c)} kg" : amount;
            }
            return x.DurationMinutes is { } minutes ? $"{minutes} min" : string.Empty;
        }
    }
}
