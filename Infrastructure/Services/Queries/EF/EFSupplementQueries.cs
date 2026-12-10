using ApplicationLibrary.Persistence.Supplements;
using Domain.Foods;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Queries.EF
{
    public class EFSupplementQueries : ISupplementQueries
    {
        private readonly CalorieDbContext _dbContext;

        public EFSupplementQueries(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IReadOnlyList<Supplement>> GetAll()
        {
            var entities = await _dbContext.Supplements.AsNoTracking().ToListAsync();
            return entities
                .Select(x => x.ToDomain())
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
    }
}
