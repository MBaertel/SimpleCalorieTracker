using Domain.Tracking;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Repositories.EF
{
    public class EFTrackingRepository : ITrackingRepository
    {
        private readonly CalorieDbContext _dbContext;

        public EFTrackingRepository(CalorieDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<bool> DeleteEntry(TimeSeriesEntry entry)
        {
            try
            {
                if (entry.GetType() == typeof(IntakeEntry))
                    _dbContext.Remove(GetIntakeEntry(entry.Timestamp));
                if (entry.GetType() == typeof(ExcersizeEntry))
                    _dbContext.Remove(GetExcersizeEntry(entry.Timestamp));
                if (entry.GetType() == typeof(WeightEntry))
                    _dbContext.Remove(GetWeightEntry(entry.Timestamp));

                await _dbContext.SaveChangesAsync();
                return true;
            } 
            catch (Exception ex)
            {
                return false;
            }
        }

        public async Task<IEnumerable<ExcersizeEntry>> GetExcersizeEntries(DateTime start, DateTime end)
        {
            return await _dbContext.ExcersizeEntries
                .AsNoTracking()
                .Where(x => x.Timestamp >= start && x.Timestamp <= end)
                .ToListAsync();
        }

        public async Task<IEnumerable<IntakeEntry>> GetIntakeEntries(DateTime start, DateTime end)
        {
            return await _dbContext.IntakeEntries
                .AsNoTracking()
                .Where(x => x.Timestamp >= start && x.Timestamp <= end)
                .ToListAsync();
        }

        public async Task<IEnumerable<WeightEntry>> GetWeightEntries(DateTime start, DateTime end)
        {
            return await _dbContext.WeightEntries
                .AsNoTracking()
                .Where(x => x.Timestamp >= start && x.Timestamp <= end)
                .ToListAsync();
        }

        public async Task<bool> InsertEntry(TimeSeriesEntry entry)
        {
            try
            {
                _dbContext.Add(entry);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        private IntakeEntry GetIntakeEntry(DateTime timestamp)
        {
            return _dbContext.IntakeEntries.FirstOrDefault(x => x.Timestamp == timestamp);
        }

        private ExcersizeEntry GetExcersizeEntry(DateTime timestamp)
        {
            return _dbContext.ExcersizeEntries.FirstOrDefault(x => x.Timestamp == timestamp);
        }

        private WeightEntry GetWeightEntry(DateTime timestamp)
        {
            return _dbContext.WeightEntries.FirstOrDefault(x => x.Timestamp == timestamp);
        }
    }
}
