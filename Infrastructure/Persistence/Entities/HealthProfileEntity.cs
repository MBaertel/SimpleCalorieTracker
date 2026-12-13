using Domain.Health;

namespace Infrastructure.Persistence.Entities
{
    /// <summary>Single-row table holding the user's health profile.</summary>
    internal class HealthProfileEntity
    {
        public const int SingletonId = 1;

        public int Id { get; set; } = SingletonId;
        public int Goals { get; set; }
        public int Parts { get; set; } = (int)PlanParts.All;
        public Sex? Sex { get; set; }
        public DateTime? BirthDate { get; set; }
        public decimal? HeightCm { get; set; }
        public ActivityLevel? ActivityLevel { get; set; }
        public decimal? BodyFatPercent { get; set; }
        public decimal? TargetWeightKg { get; set; }
        public decimal? TargetBodyFatPercent { get; set; }
        public ChangeRate Rate { get; set; }
        public decimal? WeeklyChangeKg { get; set; }
        public decimal? MeasuredBmrKcal { get; set; }
        public decimal? MaintenanceKcal { get; set; }
        public int TrainingGoals { get; set; }
        public int FocusAreas { get; set; }
        public int FlexibilityAreas { get; set; }
        public int SessionsPerWeek { get; set; }
        public int MinutesPerSession { get; set; }
        /// <summary>Bit n set = prefers training on (DayOfWeek)n.</summary>
        public int PreferredDaysMask { get; set; }
        public ExperienceLevel Experience { get; set; }
        public int Equipment { get; set; }
        public int Limitations { get; set; }
        /// <summary>Comma-separated exercise ids.</summary>
        public string ExcludedExerciseIds { get; set; } = string.Empty;
        public SessionStyle Style { get; set; }
        public bool IncludeWarmUp { get; set; }
        public bool IncludeCoolDown { get; set; }
        public ProgressionRate Progression { get; set; }
        public ProgressionMode ProgressionMode { get; set; }
        public int CheckInWeeks { get; set; } = 2;
        public DateTime? LastCheckInOn { get; set; }
        public bool CheckInReminder { get; set; } = true;
        public TimeSpan CheckInReminderTime { get; set; } = HealthProfile.DefaultReminderTime;
        public DateTime? PlanStartedOn { get; set; }
        public decimal CalorieAdjustment { get; set; }
        public DateTime? LastAdjustedOn { get; set; }

        public HealthProfile ToDomain() => new()
        {
            Goals = (HealthGoals)Goals,
            Parts = (PlanParts)Parts,
            Sex = Sex,
            BirthDate = BirthDate,
            HeightCm = HeightCm,
            ActivityLevel = ActivityLevel,
            BodyFatPercent = BodyFatPercent,
            TargetWeightKg = TargetWeightKg,
            TargetBodyFatPercent = TargetBodyFatPercent,
            Rate = Rate,
            WeeklyChangeKg = WeeklyChangeKg,
            MeasuredBmrKcal = MeasuredBmrKcal,
            MaintenanceKcal = MaintenanceKcal,
            TrainingGoals = (TrainingGoals)TrainingGoals,
            FocusAreas = (MuscleGroups)FocusAreas,
            FlexibilityAreas = (MobilityAreas)FlexibilityAreas,
            SessionsPerWeek = SessionsPerWeek,
            MinutesPerSession = MinutesPerSession,
            PreferredDays = Enum.GetValues<DayOfWeek>().Where(d => (PreferredDaysMask & (1 << (int)d)) != 0).ToList(),
            Experience = Experience,
            Equipment = (Equipment)Equipment,
            Limitations = (Limitations)Limitations,
            ExcludedExerciseIds = ExcludedExerciseIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToList(),
            Style = Style,
            IncludeWarmUp = IncludeWarmUp,
            IncludeCoolDown = IncludeCoolDown,
            Progression = Progression,
            ProgressionMode = ProgressionMode,
            CheckInWeeks = CheckInWeeks,
            LastCheckInOn = LastCheckInOn,
            CheckInReminder = CheckInReminder,
            CheckInReminderTime = CheckInReminderTime,
            PlanStartedOn = PlanStartedOn,
            CalorieAdjustment = CalorieAdjustment,
            LastAdjustedOn = LastAdjustedOn,
        };

        public void CopyFrom(HealthProfile profile)
        {
            Goals = (int)profile.Goals;
            Parts = (int)profile.Parts;
            Sex = profile.Sex;
            BirthDate = profile.BirthDate;
            HeightCm = profile.HeightCm;
            ActivityLevel = profile.ActivityLevel;
            BodyFatPercent = profile.BodyFatPercent;
            TargetWeightKg = profile.TargetWeightKg;
            TargetBodyFatPercent = profile.TargetBodyFatPercent;
            Rate = profile.Rate;
            WeeklyChangeKg = profile.WeeklyChangeKg;
            MeasuredBmrKcal = profile.MeasuredBmrKcal;
            MaintenanceKcal = profile.MaintenanceKcal;
            TrainingGoals = (int)profile.TrainingGoals;
            FocusAreas = (int)profile.FocusAreas;
            FlexibilityAreas = (int)profile.FlexibilityAreas;
            SessionsPerWeek = profile.SessionsPerWeek;
            MinutesPerSession = profile.MinutesPerSession;
            PreferredDaysMask = profile.PreferredDays.Aggregate(0, (mask, d) => mask | (1 << (int)d));
            Experience = profile.Experience;
            Equipment = (int)profile.Equipment;
            Limitations = (int)profile.Limitations;
            ExcludedExerciseIds = string.Join(",", profile.ExcludedExerciseIds.Distinct());
            Style = profile.Style;
            IncludeWarmUp = profile.IncludeWarmUp;
            IncludeCoolDown = profile.IncludeCoolDown;
            Progression = profile.Progression;
            ProgressionMode = profile.ProgressionMode;
            CheckInWeeks = profile.CheckInWeeks;
            LastCheckInOn = profile.LastCheckInOn;
            CheckInReminder = profile.CheckInReminder;
            CheckInReminderTime = profile.CheckInReminderTime;
            PlanStartedOn = profile.PlanStartedOn;
            CalorieAdjustment = profile.CalorieAdjustment;
            LastAdjustedOn = profile.LastAdjustedOn;
        }
    }
}
