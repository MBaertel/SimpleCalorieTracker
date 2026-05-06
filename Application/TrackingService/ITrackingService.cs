using Domain.Foods;
using Domain.Tracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationLibrary.TrackingService
{
    public interface ITrackingService
    {
        public Task AddIntakeEntry(Consumable consumable, decimal amount,string? note = null);
        public Task AddIntakeEntry(decimal caloriesBurned,string? note = null);
        public Task<IEnumerable<TimeSeriesEntry>> GetTimeSeriesEntries(DateTime date);
    }
}
