using ApplicationLibrary.Persistence.Scheduling;
using Domain.Tracking;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Queries.EF
{
    public class EFScheduleQueries : IScheduleQueries
    {
        private readonly CalorieDbContext _dbContext;

        public EFScheduleQueries(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IReadOnlyList<WeeklySchedule>> GetAll()
        {
            var entities = await _dbContext.Schedules
                .AsNoTracking()
                .Include(x => x.Targets)
                .ToListAsync();

            return entities.Select(x => x.ToDomain()).ToList();
        }
    }
}
