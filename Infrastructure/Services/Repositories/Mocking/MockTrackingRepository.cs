using Domain.Tracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Repositories.Mocking
{
    public class MockTrackingRepository : ITrackingRepository
    {
        private Dictionary<(DateTime timestamp,Type type),TimeSeriesEntry> _entries = new();
        public async Task<bool> DeleteEntry(TimeSeriesEntry entry)
        {
            if (_entries.TryGetValue((entry.Timestamp,entry.GetType()), out var entryEntry))
                _entries.Remove((entry.Timestamp,entry.GetType()));
            else
                return false;

            return true;
        }

        public async Task<IEnumerable<ExcersizeEntry>> GetExcersizeEntries(DateTime start, DateTime end)
        {
            return _entries
                .Where(x => x.Key.timestamp >= start && x.Key.timestamp <= end)
                .Where(x => x.Key.type == typeof(ExcersizeEntry))
                .Select(x => x.Value)
                .Cast<ExcersizeEntry>()
                .ToList();
        }

        public async Task<IEnumerable<IntakeEntry>> GetIntakeEntries(DateTime start, DateTime end)
        {
            return _entries
                .Where(x => x.Key.timestamp >= start && x.Key.timestamp <= end)
                .Where(x => x.Key.type == typeof(IntakeEntry))
                .Select(x => x.Value)
                .Cast<IntakeEntry>()
                .ToList();
        }

        public async Task<IEnumerable<WeightEntry>> GetWeightEntries(DateTime start, DateTime end)
        {
            return _entries
                .Where(x => x.Key.timestamp >= start && x.Key.timestamp <= end)
                .Where(x => x.Key.type == typeof(WeightEntry))
                .Select(x => x.Value)
                .Cast<WeightEntry>()
                .ToList();
        }

        public async Task<bool> InsertEntry(TimeSeriesEntry entry)
        {
            _entries[(entry.Timestamp,entry.GetType())] = entry;
            return true;
        }
    }
}
