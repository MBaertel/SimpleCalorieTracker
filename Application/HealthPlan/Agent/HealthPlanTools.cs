using ApplicationLibrary.Goals;
using ApplicationLibrary.TrackingService;
using ApplicationServices.EventRouting.Events.PlanEvents;
using Domain.Health;
using Domain.Tracking;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ApplicationLibrary.HealthPlan.Agent
{
    /// <summary>
    /// A partial profile update: only the fields that are set change. Also the "what if" input for previews.
    /// </summary>
    public sealed record ProfileUpdate
    {
        /// <summary>What the user wants to achieve (the survey's first question).</summary>
        public HealthGoals? Goals { get; init; }
        /// <summary>Which parts of a plan they want; None = just tracking, no targets.</summary>
        public PlanParts? Parts { get; init; }
        public Sex? Sex { get; init; }
        public DateTime? BirthDate { get; init; }
        public decimal? HeightCm { get; init; }
        public ActivityLevel? ActivityLevel { get; init; }
        /// <summary>Logged as a new weigh-in when the update is saved.</summary>
        public decimal? CurrentWeightKg { get; init; }
        public decimal? BodyFatPercent { get; init; }
        public decimal? TargetWeightKg { get; init; }
        public decimal? TargetBodyFatPercent { get; init; }
        public ChangeRate? Rate { get; init; }
        /// <summary>Own pace in kg per week (positive); replaces <see cref="Rate"/>.</summary>
        public decimal? WeeklyChangeKg { get; init; }
        /// <summary>Measured BMR in kcal; replaces the formula.</summary>
        public decimal? MeasuredBmrKcal { get; init; }
        /// <summary>Calories that keep the weight steady; replaces BMR × activity.</summary>
        public decimal? MaintenanceKcal { get; init; }
        /// <summary>
        /// Optional values to remove, by <see cref="PlanInputs"/> field name: bodyFatPercent, targetWeightKg,
        /// targetBodyFatPercent, weeklyChangeKg, measuredBmrKcal, maintenanceKcal. Applied before the values above.
        /// </summary>
        public List<string>? Clear { get; init; }
        public TrainingGoals? TrainingGoals { get; init; }
        public MuscleGroups? FocusAreas { get; init; }
        public int? SessionsPerWeek { get; init; }
        public int? MinutesPerSession { get; init; }
        public List<DayOfWeek>? PreferredDays { get; init; }
        public ExperienceLevel? Experience { get; init; }
        public Equipment? Equipment { get; init; }
        public Limitations? Limitations { get; init; }
        public SessionStyle? Style { get; init; }
        public bool? IncludeWarmUp { get; init; }
        public bool? IncludeCoolDown { get; init; }
        public ProgressionRate? Progression { get; init; }

        public HealthProfile ApplyTo(HealthProfile? profile)
        {
            var result = profile?.Clone() ?? new HealthProfile();
            foreach (var field in Clear ?? new List<string>())
            {
                switch (field)
                {
                    case PlanInputs.BodyFatPercent: result.BodyFatPercent = null; break;
                    case PlanInputs.TargetWeightKg: result.TargetWeightKg = null; break;
                    case PlanInputs.TargetBodyFatPercent: result.TargetBodyFatPercent = null; break;
                    case PlanInputs.WeeklyChangeKg: result.WeeklyChangeKg = null; break;
                    case PlanInputs.MeasuredBmrKcal: result.MeasuredBmrKcal = null; break;
                    case PlanInputs.MaintenanceKcal: result.MaintenanceKcal = null; break;
                    default: throw new ArgumentException($"'{field}' can't be cleared.", nameof(Clear));
                }
            }
            if (Goals != null)
            {
                result.Goals = Goals.Value;
                result.TrainingGoals = HealthProfile.TrainingFor(Goals.Value);
            }
            if (Parts != null) result.Parts = Parts.Value;
            if (Sex != null) result.Sex = Sex;
            if (BirthDate != null) result.BirthDate = BirthDate.Value.Date;
            if (HeightCm != null) result.HeightCm = HeightCm;
            if (ActivityLevel != null) result.ActivityLevel = ActivityLevel;
            if (BodyFatPercent != null) result.BodyFatPercent = BodyFatPercent;
            if (TargetWeightKg != null) result.TargetWeightKg = TargetWeightKg;
            if (TargetBodyFatPercent != null) result.TargetBodyFatPercent = TargetBodyFatPercent;
            if (Rate != null)
            {
                result.Rate = Rate.Value;
                // Picking a preset pace replaces an own one, unless one is given too.
                if (WeeklyChangeKg == null) result.WeeklyChangeKg = null;
            }
            if (WeeklyChangeKg != null) result.WeeklyChangeKg = WeeklyChangeKg;
            if (MeasuredBmrKcal != null) result.MeasuredBmrKcal = MeasuredBmrKcal;
            if (MaintenanceKcal != null) result.MaintenanceKcal = MaintenanceKcal;
            if (TrainingGoals != null) result.TrainingGoals = TrainingGoals.Value;
            if (FocusAreas != null) result.FocusAreas = FocusAreas.Value;
            if (SessionsPerWeek != null) result.SessionsPerWeek = SessionsPerWeek.Value;
            if (MinutesPerSession != null) result.MinutesPerSession = MinutesPerSession.Value;
            if (PreferredDays != null) result.PreferredDays = new List<DayOfWeek>(PreferredDays);
            if (Experience != null) result.Experience = Experience.Value;
            if (Equipment != null) result.Equipment = Equipment.Value;
            if (Limitations != null) result.Limitations = Limitations.Value;
            if (Style != null) result.Style = Style.Value;
            if (IncludeWarmUp != null) result.IncludeWarmUp = IncludeWarmUp.Value;
            if (IncludeCoolDown != null) result.IncludeCoolDown = IncludeCoolDown.Value;
            if (Progression != null) result.Progression = Progression.Value;
            return result;
        }
    }

    public sealed record ProfileResult(HealthProfile Profile, decimal? CurrentWeightKg, IReadOnlyList<MissingInput> MissingInputs);

    public sealed record ExerciseInfo(Guid Id, string Name, ExerciseCategory Category, MuscleGroups MuscleGroups, decimal Met,
        Equipment Equipment, Limitations Stresses, bool IsIntervals, bool IsFavourite, bool IsBuiltIn, bool IsExcluded, bool SuitsUser)
    {
        public static ExerciseInfo From(ExerciseDefinition x, HealthProfile profile) => new(x.Id, x.Name, x.Category, x.MuscleGroups, x.Met,
            x.Equipment, x.Stresses, x.IsIntervals, x.IsFavourite, x.IsBuiltIn,
            profile.ExcludedExerciseIds.Contains(x.Id), x.SuitsUser(profile.Equipment, profile.Limitations));
    }

    public sealed record NewExercise(string Name, ExerciseCategory Category, MuscleGroups MuscleGroups, decimal? Met = null,
        bool IsFavourite = true, Equipment Equipment = Equipment.None, Limitations Stresses = Limitations.None, bool IsIntervals = false);

    public sealed record TargetsResult(UserGoals Goals, GoalTargets LockedTargets);

    /// <summary>
    /// The health plan as a set of operations an assistant can call, one method per tool.
    /// Inputs and outputs are plain records that round-trip through <see cref="JsonOptions"/>;
    /// changes made here are attributed to <see cref="ChangeSource.Assistant"/>.
    /// Nothing in here talks to a language model: wrapping these as tool definitions is a separate step.
    /// </summary>
    public sealed class HealthPlanTools
    {
        /// <summary>camelCase, enums (including flags) as strings.</summary>
        public static JsonSerializerOptions JsonOptions { get; } = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() },
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };

        private readonly IHealthPlanService _plan;
        private readonly IGoalService _goals;
        private readonly IExerciseLibraryService _library;
        private readonly ITrackingService _tracking;

        public HealthPlanTools(IHealthPlanService plan, IGoalService goals, IExerciseLibraryService library, ITrackingService tracking)
        {
            _plan = plan;
            _goals = goals;
            _library = library;
            _tracking = tracking;
        }

        /// <summary>get_profile: the user's health profile, current weight and what the plan still needs.</summary>
        public async Task<ProfileResult> GetProfileAsync()
        {
            var profile = await _plan.GetProfileAsync() ?? new HealthProfile();
            var weight = await _plan.GetCurrentWeightAsync();
            return new ProfileResult(profile, weight, await _plan.GetMissingInputsAsync(profile, weight));
        }

        /// <summary>get_missing_inputs: the questions to ask before a plan can be built, in a natural order.</summary>
        public async Task<IReadOnlyList<MissingInput>> GetMissingInputsAsync() => (await GetProfileAsync()).MissingInputs;

        /// <summary>update_profile: saves the given fields (others unchanged); a current weight is logged as a weigh-in. Doesn't change targets.</summary>
        public async Task<ProfileResult> UpdateProfileAsync(ProfileUpdate update)
        {
            var profile = update.ApplyTo(await _plan.GetProfileAsync());
            if (update.CurrentWeightKg is { } weight)
                await _tracking.AddWeightEntry(weight);
            await _plan.SaveProfileAsync(profile);
            return await GetProfileAsync();
        }

        /// <summary>preview_plan: the targets and exercise plan the saved profile (plus optional what-if changes) would give. Saves nothing.</summary>
        public async Task<PlanProposal> PreviewPlanAsync(ProfileUpdate? whatIf = null)
        {
            var profile = (whatIf ?? new ProfileUpdate()).ApplyTo(await _plan.GetProfileAsync());
            return await _plan.PreviewAsync(profile, whatIf?.CurrentWeightKg);
        }

        /// <summary>
        /// apply_plan: builds the plan from the saved profile (plus optional changes, which are saved) and applies it.
        /// Targets the user set by hand stay unless listed in <paramref name="targetOverrides"/>.
        /// </summary>
        public async Task<TargetsResult> ApplyPlanAsync(ProfileUpdate? changes = null, Dictionary<GoalTargets, decimal>? targetOverrides = null)
        {
            if (changes?.CurrentWeightKg is { } weight)
                await _tracking.AddWeightEntry(weight);
            var profile = (changes ?? new ProfileUpdate()).ApplyTo(await _plan.GetProfileAsync());
            var proposal = await _plan.PreviewAsync(profile);
            var goals = await _plan.ApplyAsync(proposal, new PlanApplyOptions { Overrides = targetOverrides, Source = ChangeSource.Assistant });
            return new TargetsResult(goals, goals.LockedTargets);
        }

        /// <summary>get_targets: the current daily targets and which ones the user set by hand.</summary>
        public async Task<TargetsResult> GetTargetsAsync()
        {
            var goals = await _goals.GetGoalsAsync();
            return new TargetsResult(goals, goals.LockedTargets);
        }

        /// <summary>set_target: sets one target by hand; the plan won't change it until it is unlocked.</summary>
        public async Task<TargetsResult> SetTargetAsync(GoalTargets target, decimal value)
        {
            var goals = await _goals.OverrideAsync(target, value, ChangeSource.Assistant);
            return new TargetsResult(goals, goals.LockedTargets);
        }

        /// <summary>remove_target: tracks the given values without a target (e.g. count calories without a limit).</summary>
        public async Task<TargetsResult> RemoveTargetAsync(GoalTargets targets)
        {
            var goals = await _goals.RemoveTargetAsync(targets, ChangeSource.Assistant);
            return new TargetsResult(goals, goals.LockedTargets);
        }

        /// <summary>unlock_target: hands a target back to the plan, which recalculates it.</summary>
        public async Task<TargetsResult> UnlockTargetAsync(GoalTargets target)
        {
            var goals = await _plan.SetLockAsync(target, locked: false, ChangeSource.Assistant);
            return new TargetsResult(goals, goals.LockedTargets);
        }

        /// <summary>
        /// search_exercises: library exercises by muscle group, category, name or favourite. Each result says whether
        /// it suits the user's equipment and limitations and whether they excluded it.
        /// </summary>
        public async Task<IReadOnlyList<ExerciseInfo>> SearchExercisesAsync(MuscleGroups muscleGroups = MuscleGroups.None,
            ExerciseCategory? category = null, bool favouritesOnly = false, string? text = null)
        {
            var profile = await _plan.GetProfileAsync() ?? new HealthProfile();
            return (await _library.SearchAsync(muscleGroups, category, favouritesOnly, text)).Select(x => ExerciseInfo.From(x, profile)).ToList();
        }

        /// <summary>set_excluded: keeps an exercise out of future plans (or allows it again). Takes effect when the plan is applied.</summary>
        public async Task<ProfileResult> SetExcludedAsync(Guid exerciseId, bool isExcluded)
        {
            var profile = await _plan.GetProfileAsync() ?? new HealthProfile();
            profile.ExcludedExerciseIds.Remove(exerciseId);
            if (isExcluded) profile.ExcludedExerciseIds.Add(exerciseId);
            await _plan.SaveProfileAsync(profile);
            return await GetProfileAsync();
        }

        /// <summary>add_custom_exercise: adds an exercise to the library (a favourite by default, so plans use it).</summary>
        public async Task<ExerciseInfo> AddCustomExerciseAsync(NewExercise exercise)
        {
            var definition = new ExerciseDefinition(Guid.NewGuid(), exercise.Name, exercise.Category, exercise.MuscleGroups,
                exercise.Met ?? ExerciseDefinition.DefaultMet(exercise.Category))
            {
                IsFavourite = exercise.IsFavourite,
                Equipment = exercise.Equipment,
                Stresses = exercise.Stresses,
                IsIntervals = exercise.IsIntervals,
                DefaultSets = exercise.Category == ExerciseCategory.Strength ? 3 : null,
                DefaultReps = exercise.Category == ExerciseCategory.Strength ? 10 : null,
                DefaultMinutes = exercise.Category == ExerciseCategory.Strength ? null : 30,
            };
            await _library.SaveAsync(definition);
            return ExerciseInfo.From(definition, await _plan.GetProfileAsync() ?? new HealthProfile());
        }

        /// <summary>set_favourite: marks an exercise as a favourite (plans prefer favourites) or not.</summary>
        public async Task SetFavouriteAsync(Guid exerciseId, bool isFavourite) =>
            await _library.SetFavouriteAsync(exerciseId, isFavourite);

        /// <summary>get_progress: weight trend against the planned rate, exercise adherence and current targets.</summary>
        public Task<PlanProgress> GetProgressAsync() => _plan.GetProgressAsync();
    }
}
