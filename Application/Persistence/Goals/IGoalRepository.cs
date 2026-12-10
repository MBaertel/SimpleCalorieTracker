using Domain.Tracking;

namespace ApplicationLibrary.Persistence.Goals
{
    /// <summary>Stores the current <see cref="UserGoals"/> and their history (one snapshot per day they changed).</summary>
    public interface IGoalRepository
    {
        /// <summary>The current goals, or null if none were saved yet.</summary>
        Task<UserGoals?> Get();

        /// <summary>
        /// Saves the current goals and records them as applying from <paramref name="effectiveFrom"/> (a date).
        /// A second save on the same date replaces that date's snapshot.
        /// </summary>
        Task<bool> Save(UserGoals goals, DateTime effectiveFrom);

        /// <summary>All snapshots, oldest first.</summary>
        Task<IReadOnlyList<GoalSnapshot>> GetHistory();
    }
}
