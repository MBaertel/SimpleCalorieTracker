using Domain.Tracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Repositories
{
    public interface ITrackingRepository
    {
        Task<IEnumerable<IntakeEntry>> GetIntakeEntries(DateTime start, DateTime end);
        Task<IEnumerable<ExcersizeEntry>> GetExcersizeEntries(DateTime start, DateTime end);
        Task<IEnumerable<WeightEntry>> GetWeightEntries(DateTime start, DateTime end);
        
        Task<bool> InsertEntry(TimeSeriesEntry entry);
        Task<bool> DeleteEntry(TimeSeriesEntry entry);
    }
}
