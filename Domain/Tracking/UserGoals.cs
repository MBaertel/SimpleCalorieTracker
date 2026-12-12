namespace Domain.Tracking
{
    /// <summary>The individual targets in <see cref="UserGoals"/>; used to lock (manually set) targets.</summary>
    [Flags]
    public enum GoalTargets
    {
        None = 0,
        Calories = 1,
        Protein = 2,
        Carbs = 4,
        Fat = 8,
        Steps = 16,
        ActiveMinutesPerDay = 32,
        ActiveMinutesPerWeek = 64,
        All = Calories | Protein | Carbs | Fat | Steps | ActiveMinutesPerDay | ActiveMinutesPerWeek,
        Macros = Protein | Carbs | Fat,
        Activity = Steps | ActiveMinutesPerDay | ActiveMinutesPerWeek,
    }

    /// <summary>The user's daily (and weekly activity) targets.</summary>
    public class UserGoals
    {
        public decimal CaloriesPerDay { get; set; }
        public decimal ProteinGrams { get; set; }
        public decimal CarbsGrams { get; set; }
        public decimal FatGrams { get; set; }
        public int StepsPerDay { get; set; }
        public int ActiveMinutesPerDay { get; set; }
        public int ActiveMinutesPerWeek { get; set; }

        /// <summary>
        /// Targets the user set by hand. The health plan never overwrites these when it recalculates.
        /// </summary>
        public GoalTargets LockedTargets { get; set; }

        public bool IsLocked(GoalTargets target) => (LockedTargets & target) == target && target != GoalTargets.None;

        /// <summary>
        /// Values that are tracked without a target (e.g. calories counted, but no daily limit).
        /// Their numbers are kept, so turning a target back on starts from the last one.
        /// </summary>
        public GoalTargets WithoutTarget { get; set; }

        public bool HasTarget(GoalTargets target) => (WithoutTarget & target) == GoalTargets.None;

        /// <summary>The target, or null when the value is tracked without one.</summary>
        public decimal? TargetOrNull(GoalTargets target) => HasTarget(target) ? Get(target) : null;

        /// <summary>The value of a single target (pass exactly one flag).</summary>
        public decimal Get(GoalTargets target) => target switch
        {
            GoalTargets.Calories => CaloriesPerDay,
            GoalTargets.Protein => ProteinGrams,
            GoalTargets.Carbs => CarbsGrams,
            GoalTargets.Fat => FatGrams,
            GoalTargets.Steps => StepsPerDay,
            GoalTargets.ActiveMinutesPerDay => ActiveMinutesPerDay,
            GoalTargets.ActiveMinutesPerWeek => ActiveMinutesPerWeek,
            _ => throw new ArgumentOutOfRangeException(nameof(target), target, "Pass a single target."),
        };

        /// <summary>Sets a single target (pass exactly one flag). Whole-number targets are rounded.</summary>
        public void Set(GoalTargets target, decimal value)
        {
            switch (target)
            {
                case GoalTargets.Calories: CaloriesPerDay = value; break;
                case GoalTargets.Protein: ProteinGrams = value; break;
                case GoalTargets.Carbs: CarbsGrams = value; break;
                case GoalTargets.Fat: FatGrams = value; break;
                case GoalTargets.Steps: StepsPerDay = (int)Math.Round(value); break;
                case GoalTargets.ActiveMinutesPerDay: ActiveMinutesPerDay = (int)Math.Round(value); break;
                case GoalTargets.ActiveMinutesPerWeek: ActiveMinutesPerWeek = (int)Math.Round(value); break;
                default: throw new ArgumentOutOfRangeException(nameof(target), target, "Pass a single target.");
            }
        }

        /// <summary>Each single target, in display order.</summary>
        public static IReadOnlyList<GoalTargets> Each { get; } = new[]
        {
            GoalTargets.Calories, GoalTargets.Protein, GoalTargets.Carbs, GoalTargets.Fat,
            GoalTargets.Steps, GoalTargets.ActiveMinutesPerDay, GoalTargets.ActiveMinutesPerWeek,
        };

        public UserGoals Clone() => (UserGoals)MemberwiseClone();

        /// <summary>
        /// Starting values for each target: what a target starts at when the user turns it on.
        /// </summary>
        public static UserGoals Default => new()
        {
            CaloriesPerDay = 2100,
            ProteinGrams = 140,
            CarbsGrams = 230,
            FatGrams = 70,
            StepsPerDay = 9000,
            ActiveMinutesPerDay = 45,
            // WHO recommendation for adults.
            ActiveMinutesPerWeek = 150,
        };

        /// <summary>
        /// What a new user starts with: everything is tracked, nothing has a target until they set one
        /// (in the plan builder or under Profile). The numbers are <see cref="Default"/>'s.
        /// </summary>
        public static UserGoals Untargeted
        {
            get
            {
                var goals = Default;
                goals.WithoutTarget = GoalTargets.All;
                return goals;
            }
        }

        public DailyGoal ForDay(DateTime date) => new(date.Date, TargetOrNull(GoalTargets.Calories))
        {
            ProteinGrams = TargetOrNull(GoalTargets.Protein),
            CarbsGrams = TargetOrNull(GoalTargets.Carbs),
            FatGrams = TargetOrNull(GoalTargets.Fat),
            Steps = HasTarget(GoalTargets.Steps) ? StepsPerDay : null,
            ActiveMinutes = HasTarget(GoalTargets.ActiveMinutesPerDay) ? ActiveMinutesPerDay : null,
        };
    }
}
