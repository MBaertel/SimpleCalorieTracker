using ApplicationServices.EventRouting.Events.EntryLoggerEvents;
using ApplicationServices.EventRouting.Services;
using ApplicationServices.Utils;
using Domain.Foods;
using Domain.Tracking;
using Infrastructure.Services.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationLibrary.TrackingService
{
    public class DefaultTrackingService : ITrackingService
    {
        private readonly ITrackingRepository _trackingRepository;
        private readonly IEventBus _eventBus;
        public DefaultTrackingService(ITrackingRepository trackingRepository,IEventBus eventBus)
        {
            _trackingRepository = trackingRepository;
            _eventBus = eventBus;
        }
        
        public async Task AddIntakeEntry(Consumable consumable, decimal amount, string? note = null)
        {
            var entry = new IntakeEntry()
            {
                Timestamp = DateTime.Now,
                AmountGrams = amount,
                ConsumableId = consumable.Id,
                CaloriesConsumed = consumable.GetNutrition(amount).Calories,
                Note = note ?? ""
            };

            var success = await _trackingRepository.InsertEntry(entry);
            if (!success) return;
            
            await _eventBus.PublishAsync(new IntakeLogged(entry));
        }

        public async Task AddIntakeEntry(decimal caloriesBurned, string? note = null)
        {
            var entry = new IntakeEntry()
            {
                Timestamp = DateTime.Now,
                CaloriesConsumed = caloriesBurned,
                Note = note ?? ""
            };

            var success = await _trackingRepository.InsertEntry(entry);
            if (!success) return;

            await _eventBus.PublishAsync(new IntakeLogged(entry));
        }

        public async Task<IEnumerable<TimeSeriesEntry>> GetTimeSeriesEntries(DateTime date)
        {
            var start = date.StartOfDay();
            var end = date.EndOfDay();

            var intakeEntries = await _trackingRepository.GetIntakeEntries(start, end);
            var excersizeEntries = await _trackingRepository.GetExcersizeEntries(start, end);
            var weightEntries = await _trackingRepository.GetWeightEntries(start, end);

            var entries = intakeEntries.Cast<TimeSeriesEntry>()
                .Concat(excersizeEntries.Cast<TimeSeriesEntry>())
                .Concat(weightEntries.Cast<TimeSeriesEntry>())
                .OrderBy(x => x.Timestamp);

            return entries;
        }
    }
}
