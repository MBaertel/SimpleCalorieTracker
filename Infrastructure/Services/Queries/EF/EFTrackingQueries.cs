using ApplicationLibrary.Persistence.Tracking;
using Domain.Tracking;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Queries.EF
{
    public class EFTrackingQueries : ITrackingQueries
    {
        private readonly CalorieDbContext _dbContext;

        public EFTrackingQueries(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IReadOnlyList<TimeSeriesEntry>> GetEntries(DateTime start, DateTime end)
        {
            var result = new List<TimeSeriesEntry>();
            result.AddRange(await InRange(_dbContext.IntakeEntries, start, end));
            result.AddRange(await InRange(_dbContext.ExcersizeEntries, start, end));
            result.AddRange(await InRange(_dbContext.WeightEntries, start, end));
            result.AddRange(await InRange(_dbContext.StepsEntries, start, end));
            result.AddRange(await InRange(_dbContext.SupplementEntries, start, end));
            return result.OrderBy(x => x.Timestamp).ToList();
        }

        public async Task<CalorieTotals> GetCalorieTotals(DateTime start, DateTime end)
        {
            // SQLite cannot SUM decimal columns server-side, so select just the values and add them up here.
            var consumed = await _dbContext.IntakeEntries
                .AsNoTracking()
                .Where(x => x.Timestamp >= start && x.Timestamp <= end)
                .Select(x => x.CaloriesConsumed)
                .ToListAsync();

            var burned = await _dbContext.ExcersizeEntries
                .AsNoTracking()
                .Where(x => x.Timestamp >= start && x.Timestamp <= end)
                .Select(x => x.CaloriesBurned)
                .ToListAsync();

            return new CalorieTotals(consumed.Sum() ?? 0m, burned.Sum());
        }

        private static Task<List<T>> InRange<T>(DbSet<T> set, DateTime start, DateTime end) where T : TimeSeriesEntry =>
            set.AsNoTracking()
                .Where(x => x.Timestamp >= start && x.Timestamp <= end)
                .ToListAsync();
    }
}
