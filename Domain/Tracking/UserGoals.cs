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

        public DailyGoal ForDay(DateTime date) => new(date.Date, CaloriesPerDay)
        {
            ProteinGrams = ProteinGrams,
            CarbsGrams = CarbsGrams,
            FatGrams = FatGrams,
            Steps = StepsPerDay,
            ActiveMinutes = ActiveMinutesPerDay,
        };
    }
}
