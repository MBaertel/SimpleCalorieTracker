using ApplicationLibrary.Persistence.Tracking;
using Domain.Tracking;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Repositories.EF
{
    public class EFTrackingRepository : ITrackingRepository
    {
        private readonly CalorieDbContext _dbContext;

        public EFTrackingRepository(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<bool> Add(TimeSeriesEntry entry)
        {
            try
            {
                _dbContext.Add(entry);
                await _dbContext.SaveChangesAsync();
                // Entries are handed back to callers; don't keep tracking them (later reads are AsNoTracking).
                _dbContext.Entry(entry).State = EntityState.Detached;
                return true;
            }
            catch (Exception)
            {
                _dbContext.ChangeTracker.Clear();
                return false;
            }
        }

        public async Task<bool> RateExercise(Guid entryId, Domain.Health.SessionRating? rating)
        {
            try
            {
                return await _dbContext.ExcersizeEntries.Where(x => x.Id == entryId)
                    .ExecuteUpdateAsync(x => x.SetProperty(e => e.Rating, rating)) > 0;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<bool> Delete(TimeSeriesEntry entry)
        {
            try
            {
                var deleted = entry switch
                {
                    IntakeEntry => await _dbContext.IntakeEntries.Where(x => x.Id == entry.Id).ExecuteDeleteAsync(),
                    ExcersizeEntry => await _dbContext.ExcersizeEntries.Where(x => x.Id == entry.Id).ExecuteDeleteAsync(),
                    WeightEntry => await _dbContext.WeightEntries.Where(x => x.Id == entry.Id).ExecuteDeleteAsync(),
                    StepsEntry => await _dbContext.StepsEntries.Where(x => x.Id == entry.Id).ExecuteDeleteAsync(),
                    SupplementEntry => await _dbContext.SupplementEntries.Where(x => x.Id == entry.Id).ExecuteDeleteAsync(),
                    _ => 0
                };
                return deleted > 0;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
