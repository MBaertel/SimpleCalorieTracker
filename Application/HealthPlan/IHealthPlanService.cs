using ApplicationServices.EventRouting.Events.PlanEvents;
using Domain.Health;
using Domain.Tracking;

namespace ApplicationLibrary.HealthPlan
{
    /// <summary>
    /// Turns the user's body data and goals into calorie, macro and activity targets and a weekly exercise plan,
    /// and keeps them current as weight is logged. The single entry point for the setup wizard and an assistant.
    /// </summary>
    public interface IHealthPlanService
    {
        /// <summary>The saved profile, or null if the user hasn't started one.</summary>
        Task<HealthProfile?> GetProfileAsync();

        /// <summary>Saves the profile without changing any targets (e.g. a draft).</summary>
        Task SaveProfileAsync(HealthProfile profile);

        /// <summary>True once a plan has been applied.</summary>
        Task<bool> HasPlanAsync();

        /// <summary>The latest logged weight.</summary>
        Task<decimal?> GetCurrentWeightAsync();

        /// <summary>What the plan still needs. <paramref name="weightKg"/> defaults to the latest logged weight.</summary>
        Task<IReadOnlyList<MissingInput>> GetMissingInputsAsync(HealthProfile profile, decimal? weightKg = null);

        /// <summary>
        /// Builds a plan for <paramref name="profile"/> without saving anything.
        /// <paramref name="weightKg"/> defaults to the latest logged weight.
        /// </summary>
        /// <exception cref="InvalidOperationException">Inputs are missing (see <see cref="GetMissingInputsAsync"/>).</exception>
        Task<PlanProposal> PreviewAsync(HealthProfile profile, decimal? weightKg = null);

        /// <summary>
        /// Saves the profile and the proposal's targets (locked targets are kept unless overridden or unlocked)
        /// and replaces the generated exercise sessions. Publishes <see cref="GoalsChanged"/>.
        /// </summary>
        Task<UserGoals> ApplyAsync(PlanProposal proposal, PlanApplyOptions? options = null);

        /// <summary>
        /// Recomputes the targets from the latest weight and, once a week, corrects the calorie target from the
        /// actual weight trend. Locked targets are kept. Returns null if there is no plan to recalculate.
        /// </summary>
        Task<PlanProposal?> RecalculateAsync(ChangeSource source = ChangeSource.Auto);

        /// <summary>Locks or unlocks targets; unlocking hands them back to the plan, which recalculates them.</summary>
        Task<UserGoals> SetLockAsync(GoalTargets targets, bool locked, ChangeSource source = ChangeSource.Manual);

        Task<PlanProgress> GetProgressAsync();
    }
}
