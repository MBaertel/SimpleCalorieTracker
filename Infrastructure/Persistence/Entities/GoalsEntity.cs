using Domain.Tracking;

namespace Infrastructure.Persistence.Entities
{
    /// <summary>Single-row table holding the user's current goals.</summary>
    internal class GoalsEntity : GoalValues
    {
        public const int SingletonId = 1;

        public int Id { get; set; } = SingletonId;
    }

    /// <summary>The goals that applied from <see cref="EffectiveFrom"/> on; one row per day the goals changed.</summary>
    internal class GoalHistoryEntity : GoalValues
    {
        public int Id { get; set; }
        public DateTime EffectiveFrom { get; set; }
    }

    internal abstract class GoalValues
    {
        public decimal CaloriesPerDay { get; set; }
        public decimal ProteinGrams { get; set; }
        public decimal CarbsGrams { get; set; }
        public decimal FatGrams { get; set; }
        public int StepsPerDay { get; set; }
        public int ActiveMinutesPerDay { get; set; }
        public int ActiveMinutesPerWeek { get; set; }
        public int LockedTargets { get; set; }
        public int WithoutTarget { get; set; }

        public UserGoals ToDomain() => new()
        {
            CaloriesPerDay = CaloriesPerDay,
            ProteinGrams = ProteinGrams,
            CarbsGrams = CarbsGrams,
            FatGrams = FatGrams,
            StepsPerDay = StepsPerDay,
            ActiveMinutesPerDay = ActiveMinutesPerDay,
            ActiveMinutesPerWeek = ActiveMinutesPerWeek,
            LockedTargets = (GoalTargets)LockedTargets,
            WithoutTarget = (GoalTargets)WithoutTarget,
        };

        public void CopyFrom(UserGoals goals)
        {
            CaloriesPerDay = goals.CaloriesPerDay;
            ProteinGrams = goals.ProteinGrams;
            CarbsGrams = goals.CarbsGrams;
            FatGrams = goals.FatGrams;
            StepsPerDay = goals.StepsPerDay;
            ActiveMinutesPerDay = goals.ActiveMinutesPerDay;
            ActiveMinutesPerWeek = goals.ActiveMinutesPerWeek;
            LockedTargets = (int)goals.LockedTargets;
            WithoutTarget = (int)goals.WithoutTarget;
        }
    }
}
