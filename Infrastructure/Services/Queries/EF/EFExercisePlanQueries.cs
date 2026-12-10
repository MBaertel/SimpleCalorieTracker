using ApplicationLibrary.Persistence.Exercise;
using Domain.Tracking;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Queries.EF
{
    public class EFExercisePlanQueries : IExercisePlanQueries
    {
        private readonly CalorieDbContext _dbContext;

        public EFExercisePlanQueries(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IReadOnlyList<PlannedExercise>> GetAll()
        {
            var entities = await _dbContext.PlannedExercises.AsNoTracking().ToListAsync();
            return entities
                .Select(x => x.ToDomain())
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
    }
}
