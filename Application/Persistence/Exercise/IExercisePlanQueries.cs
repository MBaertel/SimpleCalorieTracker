using Domain.Tracking;

namespace ApplicationLibrary.Persistence.Exercise
{
    public interface IExercisePlanQueries
    {
        /// <summary>Every planned exercise, ordered by name.</summary>
        Task<IReadOnlyList<PlannedExercise>> GetAll();
    }
}
