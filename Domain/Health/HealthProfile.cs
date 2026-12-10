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

        // Training
        public TrainingGoals TrainingGoals { get; set; } = TrainingGoals.BodyComposition;
        public MuscleGroups FocusAreas { get; set; } = MuscleGroups.None;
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

        /// <summary>The target weight: the explicit one, or the one implied by the body-fat target.</summary>
        public decimal? EffectiveTargetWeightKg(decimal weightKg) =>
            TargetWeightKg ?? WeightForTargetBodyFat(weightKg);

        public HealthProfile Clone()
        {
            var copy = (HealthProfile)MemberwiseClone();
            copy.PreferredDays = new List<DayOfWeek>(PreferredDays);
            copy.ExcludedExerciseIds = new List<Guid>(ExcludedExerciseIds);
            return copy;
        }
    }
}
