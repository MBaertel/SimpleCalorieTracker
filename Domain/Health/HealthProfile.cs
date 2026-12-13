namespace Domain.Health
{
    /// <summary>
    /// What the user told us about their body and goals; the input to the health plan.
    /// Every body field is nullable so a profile can be filled in step by step (wizard or assistant);
    /// see <c>IHealthPlanService.GetMissingInputs</c> for what is still needed.
    /// The current weight is not stored here: it is always the latest logged weight.
    /// </summary>
    public class HealthProfile
    {
        // Survey: what the user wants, and which parts of a plan get them there.
        /// <summary>None for profiles from before the survey: then a target weight is still asked for.</summary>
        public HealthGoals Goals { get; set; }
        public PlanParts Parts { get; set; } = PlanParts.All;

        public bool Wants(PlanParts part) => (Parts & part) == part && part != PlanParts.None;

        /// <summary>The goal is a different weight, so the plan needs a target weight and a pace.</summary>
        public bool ChangesWeight => (Goals & (HealthGoals.LoseWeight | HealthGoals.GainWeight)) != 0;

        /// <summary>What the exercise plan trains for, following the survey's goals.</summary>
        public static TrainingGoals TrainingFor(HealthGoals goals)
        {
            var result = TrainingGoals.None;
            if ((goals & (HealthGoals.BuildMuscle | HealthGoals.GainWeight)) != 0) result |= TrainingGoals.MuscleMass;
            if (goals.HasFlag(HealthGoals.ImproveFitness)) result |= TrainingGoals.Stamina;
            if ((goals & (HealthGoals.LoseWeight | HealthGoals.StayHealthy)) != 0) result |= TrainingGoals.BodyComposition;
            return result == TrainingGoals.None ? TrainingGoals.BodyComposition : result;
        }

        /// <summary>The parts of a plan that usually get the user to these goals (what the builder suggests).</summary>
        public static PlanParts SuggestedParts(HealthGoals goals)
        {
            var parts = PlanParts.None;
            if ((goals & (HealthGoals.LoseWeight | HealthGoals.GainWeight | HealthGoals.BuildMuscle)) != 0) parts |= PlanParts.CalorieTarget;
            if ((goals & (HealthGoals.BuildMuscle | HealthGoals.ImproveFitness)) != 0) parts |= PlanParts.ExercisePlan;
            if ((goals & (HealthGoals.ImproveFitness | HealthGoals.StayHealthy)) != 0) parts |= PlanParts.ActivityTargets;
            return parts;
        }

        // Body
        public Sex? Sex { get; set; }
        public DateTime? BirthDate { get; set; }
        public decimal? HeightCm { get; set; }
        public ActivityLevel? ActivityLevel { get; set; }
        /// <summary>Current body fat in percent, if known (enables Katch-McArdle and lean-mass protein).</summary>
        public decimal? BodyFatPercent { get; set; }

        // Goal
        public decimal? TargetWeightKg { get; set; }
        public decimal? TargetBodyFatPercent { get; set; }
        public ChangeRate Rate { get; set; } = ChangeRate.Medium;
        /// <summary>The user's own pace in kg per week (always positive); replaces <see cref="Rate"/> when set.</summary>
        public decimal? WeeklyChangeKg { get; set; }

        // Energy figures the user knows better than a formula; each replaces the estimate when set.
        /// <summary>Measured resting energy use (e.g. from a lab or body-composition test), kcal per day.</summary>
        public decimal? MeasuredBmrKcal { get; set; }
        /// <summary>Calories that keep the weight steady (e.g. from months of tracking); replaces BMR × activity.</summary>
        public decimal? MaintenanceKcal { get; set; }

        // Training
        public TrainingGoals TrainingGoals { get; set; } = TrainingGoals.BodyComposition;
        /// <summary>Areas to focus on; with <see cref="TrainingGoals.Toning"/> these are the areas to shape.</summary>
        public MuscleGroups FocusAreas { get; set; } = MuscleGroups.None;
        /// <summary>Areas to stretch with <see cref="TrainingGoals.Flexibility"/>; None = all of them.</summary>
        public MobilityAreas FlexibilityAreas { get; set; } = MobilityAreas.None;
        public int SessionsPerWeek { get; set; } = 3;
        public int MinutesPerSession { get; set; } = 45;
        /// <summary>Days the user prefers to train; empty lets the plan choose.</summary>
        public List<DayOfWeek> PreferredDays { get; set; } = new();
        public ExperienceLevel Experience { get; set; } = ExperienceLevel.Intermediate;
        public Equipment Equipment { get; set; } = Equipment.FullGym;
        public Limitations Limitations { get; set; } = Limitations.None;
        /// <summary>Library exercises the user never wants in the plan.</summary>
        public List<Guid> ExcludedExerciseIds { get; set; } = new();
        public SessionStyle Style { get; set; } = SessionStyle.Mixed;
        public bool IncludeWarmUp { get; set; } = true;
        public bool IncludeCoolDown { get; set; } = true;
        public ProgressionRate Progression { get; set; } = ProgressionRate.Steady;
        public ProgressionMode ProgressionMode { get; set; } = ProgressionMode.Feedback;
        /// <summary>Weeks between check-ins when progressing by feedback (1 or 2).</summary>
        public int CheckInWeeks { get; set; } = 2;
        /// <summary>The last check-in; the next is due <see cref="CheckInWeeks"/> after it (or after the plan started).</summary>
        public DateTime? LastCheckInOn { get; set; }
        /// <summary>Notify on the day a check-in is due (and each day after until it's done).</summary>
        public bool CheckInReminder { get; set; } = true;
        /// <summary>The time of day for the check-in reminder.</summary>
        public TimeSpan CheckInReminderTime { get; set; } = DefaultReminderTime;
        public static readonly TimeSpan DefaultReminderTime = TimeSpan.FromHours(9);

        // Bookkeeping, maintained by the plan service.
        /// <summary>When the current plan was applied; weigh-ins before this don't count for adaptation.</summary>
        public DateTime? PlanStartedOn { get; set; }
        /// <summary>Learned correction to the calorie target from the actual weight trend.</summary>
        public decimal CalorieAdjustment { get; set; }
        public DateTime? LastAdjustedOn { get; set; }

        public int? AgeOn(DateTime date)
        {
            if (BirthDate is not { } birth) return null;
            var age = date.Year - birth.Year;
            if (date.Date < birth.Date.AddYears(age)) age--;
            return age;
        }

        public decimal? LeanMassKg(decimal weightKg) =>
            BodyFatPercent is { } bf ? weightKg * (1 - bf / 100m) : null;

        /// <summary>
        /// The weight at which the current lean mass would be at the target body fat,
        /// or null if either body-fat value is missing.
        /// </summary>
        public decimal? WeightForTargetBodyFat(decimal weightKg) =>
            LeanMassKg(weightKg) is { } lean && TargetBodyFatPercent is { } target && target < 100
                ? Math.Round(lean / (1 - target / 100m), 1)
                : null;

        /// <summary>
        /// The target weight: the explicit one, or the one implied by the body-fat target.
        /// None when the survey's goals keep the weight (a body-fat target then means a recomposition).
        /// </summary>
        public decimal? EffectiveTargetWeightKg(decimal weightKg) =>
            Goals != HealthGoals.None && !ChangesWeight ? null : TargetWeightKg ?? WeightForTargetBodyFat(weightKg);

        public HealthProfile Clone()
        {
            var copy = (HealthProfile)MemberwiseClone();
            copy.PreferredDays = new List<DayOfWeek>(PreferredDays);
            copy.ExcludedExerciseIds = new List<Guid>(ExcludedExerciseIds);
            return copy;
        }
    }
}
