using ApplicationLibrary.Persistence.Health;
using Domain.Health;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Queries.EF
{
    public class EFExerciseLibraryQueries : IExerciseLibraryQueries
    {
        private readonly CalorieDbContext _dbContext;

        public EFExerciseLibraryQueries(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public Task<IReadOnlyList<ExerciseDefinition>> GetAll() => Search();

        public async Task<IReadOnlyList<ExerciseDefinition>> Search(MuscleGroups muscleGroups = MuscleGroups.None,
            ExerciseCategory? category = null, bool favouritesOnly = false, string? text = null)
        {
            var query = _dbContext.ExerciseLibrary.AsNoTracking();
            if (muscleGroups != MuscleGroups.None)
            {
                var mask = (int)muscleGroups;
                query = query.Where(x => (x.MuscleGroups & mask) != 0);
            }
            if (category is { } c) query = query.Where(x => x.Category == c);
            if (favouritesOnly) query = query.Where(x => x.IsFavourite);

            // Built-ins first (new built-ins are numbered after older user exercises), then the user's own.
            var entities = await query.OrderByDescending(x => x.IsBuiltIn).ThenBy(x => x.SortOrder).ToListAsync();
            var result = entities.Select(x => x.ToDomain());
            // Case-insensitive matching is done here; SQLite's LIKE only folds ASCII.
            if (!string.IsNullOrWhiteSpace(text))
                result = result.Where(x => x.Name.Contains(text.Trim(), StringComparison.CurrentCultureIgnoreCase));
            return result.ToList();
        }
    }
}
