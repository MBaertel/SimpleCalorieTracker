using Domain.Tracking;

namespace ApplicationLibrary.ExercisePlan
{
    /// <summary>A planned session on a given day, and whether it has been logged as done.</summary>
    public sealed record PlannedSession(PlannedExercise Exercise, DateTime Day, bool IsDone);

    /// <summary>Sessions done out of those planned (only days up to today count).</summary>
    public sealed record PlanAdherence(int Done, int Planned);

    public interface IExercisePlanService
    {
        Task<IReadOnlyList<PlannedExercise>> GetPlanAsync();
        Task SaveAsync(PlannedExercise exercise);
        Task DeleteAsync(Guid id);

        /// <summary>Sessions planned on <paramref name="day"/>.</summary>
        Task<IReadOnlyList<PlannedSession>> GetSessionsAsync(DateTime day);

        /// <summary>
        /// Logs a planned session as done on <paramref name="day"/> (an exercise entry linked to the plan),
        /// with how it went and what was actually done, if the user said. Time and calories follow the amounts done.
        /// </summary>
        Task LogSessionAsync(PlannedExercise exercise, DateTime day, Domain.Health.SessionRating? rating = null, SessionResult? done = null);

        Task<PlanAdherence> GetAdherenceAsync(DateTime start, DateTime end);
    }
}
