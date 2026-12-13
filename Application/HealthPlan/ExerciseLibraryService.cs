using ApplicationLibrary.Persistence.Health;
using Domain.Health;

namespace ApplicationLibrary.HealthPlan
{
    /// <summary>The exercises plans are built from: the built-in catalogue plus the user's own.</summary>
    public interface IExerciseLibraryService
    {
        Task<IReadOnlyList<ExerciseDefinition>> GetAllAsync();
        Task<IReadOnlyList<ExerciseDefinition>> SearchAsync(MuscleGroups muscleGroups = MuscleGroups.None,
            ExerciseCategory? category = null, bool favouritesOnly = false, string? text = null);
        Task<ExerciseDefinition?> GetAsync(Guid id);
        /// <summary>Adds or updates a user exercise (built-ins can only be favourited).</summary>
        Task SaveAsync(ExerciseDefinition exercise);
        Task DeleteAsync(Guid id);
        Task SetFavouriteAsync(Guid id, bool isFavourite);
    }

    public class ExerciseLibraryService : IExerciseLibraryService
    {
        private readonly IExerciseLibraryRepository _repository;
        private readonly IExerciseLibraryQueries _queries;

        public ExerciseLibraryService(IExerciseLibraryRepository repository, IExerciseLibraryQueries queries)
        {
            _repository = repository;
            _queries = queries;
        }

        public Task<IReadOnlyList<ExerciseDefinition>> GetAllAsync() => _queries.GetAll();

        public Task<IReadOnlyList<ExerciseDefinition>> SearchAsync(MuscleGroups muscleGroups = MuscleGroups.None,
            ExerciseCategory? category = null, bool favouritesOnly = false, string? text = null) =>
            _queries.Search(muscleGroups, category, favouritesOnly, text);

        public Task<ExerciseDefinition?> GetAsync(Guid id) => _repository.Get(id);

        public async Task SaveAsync(ExerciseDefinition exercise)
        {
            if (exercise.IsBuiltIn) throw new InvalidOperationException("Built-in exercises can't be changed.");
            // A stretch may name only the areas it stretches.
            if (exercise.MuscleGroups == MuscleGroups.None && exercise.Stretches == MobilityAreas.None)
                throw new ArgumentException("Pick at least one muscle group (or, for mobility, an area it stretches).", nameof(exercise));

            var saved = await _repository.Get(exercise.Id) == null
                ? await _repository.Add(exercise)
                : await _repository.Update(exercise);
            if (!saved) throw new InvalidOperationException("The exercise could not be saved.");
        }

        public async Task DeleteAsync(Guid id)
        {
            if (!await _repository.Delete(id)) throw new InvalidOperationException("The exercise could not be deleted.");
        }

        public async Task SetFavouriteAsync(Guid id, bool isFavourite)
        {
            if (!await _repository.SetFavourite(id, isFavourite)) throw new InvalidOperationException("The exercise wasn't found.");
        }
    }
}
