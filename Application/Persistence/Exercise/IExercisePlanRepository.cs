using Domain.Tracking;

namespace ApplicationLibrary.Persistence.Exercise
{
    /// <summary>Write side for the weekly exercise plan. For listing use <see cref="IExercisePlanQueries"/>.</summary>
    public interface IExercisePlanRepository
    {
        Task<PlannedExercise?> Get(Guid id);
        Task<bool> Add(PlannedExercise exercise);
        Task<bool> Update(PlannedExercise exercise);
        Task<bool> Delete(Guid id);
    }
}
