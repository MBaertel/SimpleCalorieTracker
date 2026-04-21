using ApplicationServices.Utils;
using Infrastructure.Services.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationServices.DailySummary
{
    public class DailySummaryService : IDailySummaryService
    {
        private readonly ITrackingRepository _trackingRepository;

        public DailySummaryService(ITrackingRepository trackingRepository)
        {
            _trackingRepository = trackingRepository;
        }

        public async Task<DailySummary> GetDailySummaryAsync(DateTime date)
        {
            var intakeEntries = await _trackingRepository.GetIntakeEntries(date.StartOfDay(),date.EndOfDay());
            var excersizeEntries = await _trackingRepository.GetExcersizeEntries(date.StartOfDay(),date.EndOfDay());

            var intakeTotal = intakeEntries.Sum(x => x.CaloriesConsumed);
            var burnedTotal = excersizeEntries.Sum(x => x.CaloriesBurned);

            return new DailySummary()
            {
                CaloriesBurned = (int)burnedTotal,
                CaloriesConsumed = (int)intakeTotal.Value
            };
        }
    }
}
