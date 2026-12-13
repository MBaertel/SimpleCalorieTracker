using ApplicationLibrary.ExercisePlan;
using ApplicationLibrary.Goals;
using ApplicationLibrary.Persistence.Health;
using ApplicationLibrary.Persistence.Tracking;
using ApplicationServices.EventRouting.Events.PlanEvents;
using ApplicationServices.EventRouting.Services;
using ApplicationServices.Utils;
using Domain.Health;
using Domain.Tracking;

namespace ApplicationLibrary.HealthPlan
{
    public class HealthPlanService : IHealthPlanService
    {
        /// <summary>The calorie target moves at most this much per weekly correction…</summary>
        public const decimal MaxAdjustmentStep = 150m;
        /// <summary>…and the corrections add up to at most this much.</summary>
        public const decimal MaxTotalAdjustment = 500m;
        /// <summary>Weigh-ins must span at least this many days before the trend is trusted.</summary>
        public const int MinTrendDays = 14;
        public const int TrendWindowDays = 28;
        public const int AdjustmentIntervalDays = 7;

        private static readonly DateTime Beginning = new(2000, 1, 1);

        private readonly IHealthProfileRepository _profiles;
        private readonly IGoalService _goals;
        private readonly IExercisePlanService _exercisePlan;
        private readonly IExerciseLibraryQueries _library;
        private readonly ITrackingQueries _tracking;
        private readonly IEventBus _eventBus;
        private readonly TimeProvider _clock;
        // Recalculations are triggered by events; keep them (and applies) from overlapping.
        private readonly SemaphoreSlim _gate = new(1, 1);

        public HealthPlanService(IHealthProfileRepository profiles, IGoalService goals, IExercisePlanService exercisePlan,
            IExerciseLibraryQueries library, ITrackingQueries tracking, IEventBus eventBus, TimeProvider? clock = null)
        {
            _profiles = profiles;
            _goals = goals;
            _exercisePlan = exercisePlan;
            _library = library;
            _tracking = tracking;
            _eventBus = eventBus;
            _clock = clock ?? TimeProvider.System;
        }

        private DateTime Today => _clock.GetLocalNow().Date;

        public Task<HealthProfile?> GetProfileAsync() => _profiles.Get();

        public async Task SaveProfileAsync(HealthProfile profile)
        {
            if (!await _profiles.Save(profile)) throw new InvalidOperationException("The profile could not be saved.");
            await _eventBus.PublishAsync(new ProfileChanged(profile.Clone()));
        }

        public async Task<bool> HasPlanAsync() => (await _profiles.Get())?.PlanStartedOn != null;

        public async Task<decimal?> GetCurrentWeightAsync() =>
            (await WeightsAsync(Beginning)).LastOrDefault()?.WeightKg;

        public async Task<IReadOnlyList<MissingInput>> GetMissingInputsAsync(HealthProfile profile, decimal? weightKg = null) =>
            PlanInputs.Check(profile, weightKg ?? await GetCurrentWeightAsync(), Today);

        public async Task<PlanProposal> PreviewAsync(HealthProfile profile, decimal? weightKg = null)
        {
            var weight = weightKg ?? await GetCurrentWeightAsync();
            var missing = PlanInputs.Check(profile, weight, Today);
            if (missing.Count > 0)
                throw new InvalidOperationException("Some details are missing: " + string.Join(" ", missing.Select(x => x.Question)));

            return Build(profile, weight, await _library.GetAll());
        }

        /// <summary>Only the parts of the plan the profile asks for are worked out; the inputs for them are complete.</summary>
        private PlanProposal Build(HealthProfile profile, decimal? weightKg, IReadOnlyList<ExerciseDefinition> library)
        {
            EnergyEstimate? energy = null;
            MacroTargets? macros = null;
            if (profile.Wants(PlanParts.CalorieTarget))
            {
                energy = EnergyCalculator.Estimate(profile, weightKg!.Value, Today);
                macros = MacroCalculator.Calculate(profile, weightKg.Value, energy.TargetKcal, energy.Direction);
            }
            var exercises = profile.Wants(PlanParts.ExercisePlan)
                ? ExercisePlanGenerator.Generate(profile, library, weightKg!.Value)
                : new GeneratedExercisePlan(Array.Empty<ProposedSession>(), Array.Empty<PlanNote>());

            var training = profile.Wants(PlanParts.ExercisePlan);
            var activeWeek = training ? Math.Max(150, profile.SessionsPerWeek * profile.MinutesPerSession) : 150;
            var activeDay = training && profile.SessionsPerWeek > 0 ? profile.MinutesPerSession : 30;
            var steps = profile.ActivityLevel switch
            {
                ActivityLevel.Sedentary => 7000,
                ActivityLevel.Light => 8000,
                ActivityLevel.Moderate => 9000,
                ActivityLevel.Active => 10000,
                ActivityLevel.VeryActive => 11000,
                // Unknown when the user gave their own maintenance calories.
                _ => 9000,
            };

            var target = weightKg is { } w ? profile.EffectiveTargetWeightKg(w) : null;
            var height = profile.HeightCm is { } h and >= 100 and <= 250 ? h : (decimal?)null;
            var notes = (energy?.Notes ?? Array.Empty<PlanNote>()).Concat(macros?.Notes ?? Array.Empty<PlanNote>()).Concat(exercises.Notes).ToList();
            if (profile.Parts == PlanParts.None)
                notes.Add(PlanNote.Info("trackingOnly", "No targets: you track what you eat and do, and can add a target at any time."));
            return new PlanProposal(
                profile.Clone(), weightKg, target,
                weightKg is { } bw && height is { } bh ? EnergyCalculator.Bmi(bw, bh) : null,
                target is { } t && height is { } th ? EnergyCalculator.Bmi(t, th) : null,
                energy, macros, steps, activeDay, activeWeek, exercises.Sessions, notes);
        }

        public async Task<UserGoals> ApplyAsync(PlanProposal proposal, PlanApplyOptions? options = null)
        {
            await _gate.WaitAsync();
            try
            {
                return await ApplyCoreAsync(proposal, options ?? new PlanApplyOptions());
            }
            finally
            {
                _gate.Release();
            }
        }

        private async Task<UserGoals> ApplyCoreAsync(PlanProposal proposal, PlanApplyOptions options)
        {
            var goals = await _goals.GetGoalsAsync();
            goals.LockedTargets &= ~options.Unlock;

            var proposed = proposal.ToGoals();
            // Macros follow the calorie target in effect, which may be one the user set by hand.
            decimal? kcal = options.Overrides != null && options.Overrides.TryGetValue(GoalTargets.Calories, out var ownKcal) ? ownKcal
                : goals.IsLocked(GoalTargets.Calories) ? goals.TargetOrNull(GoalTargets.Calories)
                : proposed.TargetOrNull(GoalTargets.Calories);
            if (kcal is { } k && k > 0 && k != proposed.TargetOrNull(GoalTargets.Calories) && proposal.MacrosFor(k) is { } macros)
            {
                proposed.ProteinGrams = macros.ProteinGrams;
                proposed.CarbsGrams = macros.CarbsGrams;
                proposed.FatGrams = macros.FatGrams;
                proposed.WithoutTarget &= ~GoalTargets.Macros;
            }
            foreach (var target in UserGoals.Each)
            {
                if (options.Overrides != null && options.Overrides.TryGetValue(target, out var value))
                {
                    goals.Set(target, value);
                    goals.WithoutTarget &= ~target;
                    goals.LockedTargets |= target;
                }
                else if (goals.IsLocked(target))
                {
                    // The user's own: a value or no target, either way the plan leaves it.
                }
                else if (proposed.HasTarget(target))
                {
                    goals.Set(target, proposed.Get(target));
                    goals.WithoutTarget &= ~target;
                }
                else
                {
                    // Tracked without a target; the old number is kept for when a target is turned back on.
                    goals.WithoutTarget |= target;
                }
            }
            await _goals.SaveGoalsAsync(goals);

            var profile = proposal.Profile.Clone();
            // A new or rebuilt plan starts the adaptation window afresh; automatic updates continue the current one.
            if (options.Source != ChangeSource.Auto || profile.PlanStartedOn == null)
                profile.PlanStartedOn = Today;
            // New sessions: the next check-in counts from today.
            if (options.ReplaceExercises) profile.LastCheckInOn = null;
            await SaveProfileAsync(profile);

            if (options.ReplaceExercises)
            {
                foreach (var old in (await _exercisePlan.GetPlanAsync()).Where(x => x.IsGenerated))
                    await _exercisePlan.DeleteAsync(old.Id);
                foreach (var session in proposal.Sessions.Where(x => x.Days.Count > 0))
                    await _exercisePlan.SaveAsync(session.ToPlannedExercise(Today, profile.ProgressionMode == ProgressionMode.Feedback));
            }

            await _eventBus.PublishAsync(new GoalsChanged(goals, options.Source));
            return goals;
        }

        public async Task<PlanProposal?> RecalculateAsync(ChangeSource source = ChangeSource.Auto)
        {
            await _gate.WaitAsync();
            try
            {
                var profile = await _profiles.Get();
                if (profile?.PlanStartedOn == null) return null;

                var weights = await WeightsAsync(Beginning);
                // Weight changes only matter to the calorie target and the calories sessions burn.
                if (weights.Count == 0 || !profile.Wants(PlanParts.CalorieTarget) && !profile.Wants(PlanParts.ExercisePlan)) return null;
                var weight = weights[^1].WeightKg;
                if (PlanInputs.Check(profile, weight, Today).Count > 0) return null;

                var library = await _library.GetAll();
                if (profile.Wants(PlanParts.CalorieTarget)) AdaptToTrend(profile, weight, weights);

                var proposal = Build(profile, weight, library);
                // Before applying, so listeners of GoalsChanged see the updated sessions too.
                await RefreshSessionCaloriesAsync(weight, library);
                await ApplyCoreAsync(proposal, new PlanApplyOptions { Source = source, ReplaceExercises = false });
                return proposal;
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>
        /// Once a week, compare the weight trend since the plan started with the planned rate and nudge the
        /// calorie target: formulas estimate energy use within ±10 %, the scale shows the real answer.
        /// </summary>
        private void AdaptToTrend(HealthProfile profile, decimal weight, IReadOnlyList<WeightEntry> weights)
        {
            var today = Today;
            if (profile.LastAdjustedOn is { } last && (today - last.Date).TotalDays < AdjustmentIntervalDays) return;

            var start = profile.PlanStartedOn!.Value.Date;
            if (start < today.AddDays(-TrendWindowDays)) start = today.AddDays(-TrendWindowDays);
            var fit = Trend.Fit(weights.Where(x => x.Timestamp >= start).Select(x => (x.Timestamp, x.WeightKg)), minSpanDays: MinTrendDays);
            if (fit == null) return;

            var planned = EnergyCalculator.Estimate(profile, weight, today).WeeklyChangeKg;
            var actual = (decimal)fit.SlopePerDay * 7m;
            // Losing slower than planned (actual > planned) means energy use was overestimated: eat less.
            var step = Math.Clamp((planned - actual) * EnergyCalculator.KcalPerKg / 7m, -MaxAdjustmentStep, MaxAdjustmentStep);
            step = Math.Round(step / 10m) * 10m;
            profile.CalorieAdjustment = Math.Clamp(profile.CalorieAdjustment + step, -MaxTotalAdjustment, MaxTotalAdjustment);
            profile.LastAdjustedOn = today;
        }

        /// <summary>Calories burned depend on body weight; keep generated sessions' estimates current.</summary>
        private async Task RefreshSessionCaloriesAsync(decimal weight, IReadOnlyList<ExerciseDefinition> library)
        {
            var mets = library.ToDictionary(x => x.Id, x => x.Met);
            foreach (var session in await _exercisePlan.GetPlanAsync())
            {
                if (!session.IsGenerated || session.ExerciseId is not { } id || session.DurationMinutes is not { } minutes) continue;
                if (!mets.TryGetValue(id, out var met)) continue;
                var kcal = ExercisePlanGenerator.EstimateCalories(met, weight, minutes);
                if (kcal == session.EstimatedCalories) continue;
                session.EstimatedCalories = kcal;
                await _exercisePlan.SaveAsync(session);
            }
        }

        public async Task<UserGoals> SetLockAsync(GoalTargets targets, bool locked, ChangeSource source = ChangeSource.Manual)
        {
            var goals = await _goals.GetGoalsAsync();
            goals.LockedTargets = locked ? goals.LockedTargets | targets : goals.LockedTargets & ~targets;
            await _goals.SaveGoalsAsync(goals);

            if (!locked && await RecalculateAsync(source) != null)
                return await _goals.GetGoalsAsync();

            await _eventBus.PublishAsync(new GoalsChanged(goals, source));
            return goals;
        }

        public async Task<PlanProgress> GetProgressAsync()
        {
            var profile = await _profiles.Get();
            var goals = await _goals.GetGoalsAsync();
            var weights = await WeightsAsync(Beginning);
            var weight = weights.LastOrDefault()?.WeightKg;
            var today = Today;

            // Adherence counts the last four weeks, but not days before the plan existed.
            var since = today.AddDays(-TrendWindowDays + 1);
            if (profile?.PlanStartedOn is { } started && started.Date > since) since = started.Date;
            var adherence = await _exercisePlan.GetAdherenceAsync(since, today);
            if (profile?.PlanStartedOn == null)
                return new PlanProgress(false, weight, profile?.TargetWeightKg, null, null, null, adherence.Done, adherence.Planned, goals);
            if (weight == null)
                return new PlanProgress(true, null, profile.TargetWeightKg, null, null, null, adherence.Done, adherence.Planned, goals);

            var target = profile.EffectiveTargetWeightKg(weight.Value);
            decimal? planned = null;
            DateTime? eta = null;
            if (goals.HasTarget(GoalTargets.Calories) && PlanInputs.Check(profile, weight, today, PlanParts.CalorieTarget).Count == 0)
            {
                // The expected pace follows the calorie target in effect, which may be one the user set by hand.
                var energy = EnergyCalculator.Estimate(profile, weight.Value, today);
                planned = Math.Round((goals.CaloriesPerDay - (energy.Tdee + energy.Adjustment)) * 7m / EnergyCalculator.KcalPerKg, 2);
                if (target is { } t && planned != 0 && Math.Sign(planned.Value) == Math.Sign(t - weight.Value) && Math.Abs(t - weight.Value) >= 0.5m)
                    eta = today.AddDays((double)Math.Ceiling(Math.Abs(t - weight.Value) / Math.Abs(planned.Value) * 7m));
            }
            var fit = Trend.Fit(weights.Where(x => x.Timestamp >= today.AddDays(-TrendWindowDays)).Select(x => (x.Timestamp, x.WeightKg)));
            decimal? actual = fit == null ? null : Math.Round((decimal)fit.SlopePerDay * 7m, 2);

            return new PlanProgress(true, weight, target, planned, actual, eta, adherence.Done, adherence.Planned, goals);
        }

        private async Task<IReadOnlyList<WeightEntry>> WeightsAsync(DateTime start) =>
            (await _tracking.GetEntries(start, Today.EndOfDay()))
                .OfType<WeightEntry>()
                .OrderBy(x => x.Timestamp)
                .ToList();
    }
}
