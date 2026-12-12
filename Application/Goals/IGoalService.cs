using ApplicationServices.EventRouting.Events.PlanEvents;
using Domain.Tracking;

namespace ApplicationLibrary.Goals
{
    public interface IGoalService
    {
        /// <summary>The user's current goals; until any are set, everything is tracked without a target.</summary>
        Task<UserGoals> GetGoalsAsync();

        /// <summary>Saves the current goals; they apply from today on (earlier days keep their targets).</summary>
        Task SaveGoalsAsync(UserGoals goals);

        /// <summary>
        /// Records the starting goals (no targets) as of today if no goals were ever saved, so every day from the
        /// first day of use has an entry and the days before it have none. Call once at startup.
        /// </summary>
        Task EnsureStartedAsync();

        /// <summary>The targets over time.</summary>
        Task<GoalHistory> GetHistoryAsync();

        /// <summary>
        /// Sets one target by hand and locks it, so the health plan won't overwrite it.
        /// Publishes <see cref="GoalsChanged"/>.
        /// </summary>
        Task<UserGoals> OverrideAsync(GoalTargets target, decimal value, ChangeSource source = ChangeSource.Manual);

        /// <summary>
        /// Tracks the given values without a target from today on, and locks them so the health plan won't set
        /// one again. Publishes <see cref="GoalsChanged"/>.
        /// </summary>
        Task<UserGoals> RemoveTargetAsync(GoalTargets targets, ChangeSource source = ChangeSource.Manual);

        /// <summary>The targets that applied on <paramref name="day"/>, or null when it has none listed.</summary>
        Task<DailyGoal?> GetTargetAsync(DateTime day);
    }
}
