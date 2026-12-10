using ApplicationServices.EventRouting.Events.PlanEvents;
using Domain.Tracking;

namespace ApplicationLibrary.Goals
{
    public interface IGoalService
    {
        /// <summary>The user's current goals; defaults until they are changed.</summary>
        Task<UserGoals> GetGoalsAsync();

        /// <summary>Saves the current goals; they apply from today on (earlier days keep their targets).</summary>
        Task SaveGoalsAsync(UserGoals goals);

        /// <summary>
        /// Records the default goals as starting today if no goals were ever saved, so the first day of use
        /// has targets and the days before it have none. Call once at startup.
        /// </summary>
        Task EnsureStartedAsync();

        /// <summary>The targets over time.</summary>
        Task<GoalHistory> GetHistoryAsync();

        /// <summary>
        /// Sets one target by hand and locks it, so the health plan won't overwrite it.
        /// Publishes <see cref="GoalsChanged"/>.
        /// </summary>
        Task<UserGoals> OverrideAsync(GoalTargets target, decimal value, ChangeSource source = ChangeSource.Manual);

        /// <summary>The targets that applied on <paramref name="day"/>, or null when it has none listed.</summary>
        Task<DailyGoal?> GetTargetAsync(DateTime day);
    }
}
