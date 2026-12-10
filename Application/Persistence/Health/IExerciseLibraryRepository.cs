using Domain.Health;

namespace ApplicationLibrary.Persistence.Health
{
    /// <summary>Write side of the exercise library. For listing use <see cref="IExerciseLibraryQueries"/>.</summary>
    public interface IExerciseLibraryRepository
    {
        Task<ExerciseDefinition?> Get(Guid id);
        Task<bool> Add(ExerciseDefinition exercise);
        Task<bool> Update(ExerciseDefinition exercise);
        /// <summary>Deletes a user-added exercise; built-ins can't be deleted.</summary>
        Task<bool> Delete(Guid id);
        Task<bool> SetFavourite(Guid id, bool isFavourite);
    }
}
