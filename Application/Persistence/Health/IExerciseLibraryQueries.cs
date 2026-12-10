using Domain.Health;

namespace ApplicationLibrary.Persistence.Health
{
    public interface IExerciseLibraryQueries
    {
        /// <summary>The whole library in preference order (built-in catalogue order, then user exercises).</summary>
        Task<IReadOnlyList<ExerciseDefinition>> GetAll();

        /// <summary>
        /// Exercises that work any of <paramref name="muscleGroups"/> (all if None), optionally of one category
        /// and/or only favourites, in preference order.
        /// </summary>
        Task<IReadOnlyList<ExerciseDefinition>> Search(MuscleGroups muscleGroups = MuscleGroups.None,
            ExerciseCategory? category = null, bool favouritesOnly = false, string? text = null);
    }
}
