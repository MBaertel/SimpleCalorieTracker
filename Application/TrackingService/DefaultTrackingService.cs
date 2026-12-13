using ApplicationLibrary.Persistence.Tracking;
using ApplicationServices.EventRouting.Events.EntryLoggerEvents;
using ApplicationServices.EventRouting.Services;
using ApplicationServices.Utils;
using Domain.Foods;
using Domain.Tracking;

namespace ApplicationLibrary.TrackingService
{
    public class DefaultTrackingService : ITrackingService
    {
        private readonly ITrackingRepository _trackingRepository;
        private readonly ITrackingQueries _trackingQueries;
        private readonly IEventBus _eventBus;
        private readonly TimeProvider _clock;

        public DefaultTrackingService(ITrackingRepository trackingRepository, ITrackingQueries trackingQueries, IEventBus eventBus,
            TimeProvider? clock = null)
        {
            _trackingRepository = trackingRepository;
            _trackingQueries = trackingQueries;
            _eventBus = eventBus;
            _clock = clock ?? TimeProvider.System;
        }

        public async Task<IntakeEntry> AddIntakeEntry(Consumable consumable, decimal grams, string? note = null, DateTime? day = null)
        {
            if (grams <= 0) throw new ArgumentOutOfRangeException(nameof(grams), "The amount must be more than 0 g.");

            var entry = new IntakeEntry
            {
                Timestamp = TimestampFor(day),
                AmountGrams = grams,
                ConsumableId = consumable.Id,
                Note = note ?? string.Empty
            };
            entry.SetNutrition(consumable.GetNutrition(grams));

            await SaveAsync(entry);
            await _eventBus.PublishAsync(new IntakeLogged(entry));
            return entry;
        }

        public async Task<IntakeEntry> AddIntakeEntry(decimal calories, string? note = null, DateTime? day = null)
        {
            if (calories <= 0) throw new ArgumentOutOfRangeException(nameof(calories), "Calories must be positive.");

            var entry = new IntakeEntry
            {
                Timestamp = TimestampFor(day),
                CaloriesConsumed = calories,
                Note = note ?? string.Empty
            };

            await SaveAsync(entry);
            await _eventBus.PublishAsync(new IntakeLogged(entry));
            return entry;
        }

        public async Task<ExcersizeEntry> AddExerciseEntry(string name, decimal caloriesBurned, int? durationMinutes = null,
            Guid? plannedExerciseId = null, DateTime? day = null, Domain.Health.SessionRating? rating = null, SessionResult? result = null)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A name is required.", nameof(name));
            if (caloriesBurned < 0) throw new ArgumentOutOfRangeException(nameof(caloriesBurned), "Calories can't be negative.");
            if (durationMinutes is <= 0) throw new ArgumentOutOfRangeException(nameof(durationMinutes), "The duration must be positive.");
            if (result is { Sets: < 0 } or { Reps: < 0 } or { WeightKg: < 0 } or { Minutes: < 0 })
                throw new ArgumentOutOfRangeException(nameof(result), "The amounts can't be negative.");

            var entry = new ExcersizeEntry
            {
                Timestamp = TimestampFor(day),
                Name = name.Trim(),
                CaloriesBurned = caloriesBurned,
                DurationMinutes = durationMinutes,
                PlannedExerciseId = plannedExerciseId,
                Rating = rating,
                Sets = result?.Sets,
                Reps = result?.Reps,
                WeightKg = result?.WeightKg,
            };

            await SaveAsync(entry);
            await _eventBus.PublishAsync(new ExcersizeLogged(entry));
            return entry;
        }

        public async Task<WeightEntry> AddWeightEntry(decimal weightKg, DateTime? day = null)
        {
            if (weightKg is <= 0 or > 700) throw new ArgumentOutOfRangeException(nameof(weightKg), "That isn't a plausible weight.");

            var entry = new WeightEntry { Timestamp = TimestampFor(day), WeightKg = weightKg };

            await SaveAsync(entry);
            await _eventBus.PublishAsync(new WeightLogged(entry));
            return entry;
        }

        public async Task<SupplementEntry> AddSupplementEntry(Supplement supplement, decimal doses = 1, DateTime? day = null)
        {
            if (doses <= 0) throw new ArgumentOutOfRangeException(nameof(doses), "Take at least part of a dose.");

            var entry = new SupplementEntry
            {
                Timestamp = TimestampFor(day),
                SupplementId = supplement.Id,
                Doses = doses,
                Micronutrients = supplement.GetMicronutrients(doses),
                Note = supplement.Name,
            };

            await SaveAsync(entry);
            await _eventBus.PublishAsync(new SupplementLogged(entry));
            return entry;
        }

        public async Task<StepsEntry> SetSteps(DateTime day, int steps)
        {
            if (steps < 0) throw new ArgumentOutOfRangeException(nameof(steps), "Steps can't be negative.");

            var existing = (await _trackingQueries.GetEntries(day.StartOfDay(), day.EndOfDay())).OfType<StepsEntry>().ToList();
            foreach (var old in existing)
                await _trackingRepository.Delete(old);

            var entry = new StepsEntry { Timestamp = day.Date, Steps = steps };
            await SaveAsync(entry);
            await _eventBus.PublishAsync(new StepsLogged(entry));
            return entry;
        }

        public async Task<bool> DeleteEntry(TimeSeriesEntry entry)
        {
            if (!await _trackingRepository.Delete(entry)) return false;
            await _eventBus.PublishAsync(new EntryDeleted(entry));
            return true;
        }

        public async Task<IEnumerable<TimeSeriesEntry>> GetTimeSeriesEntries(DateTime date) =>
            await _trackingQueries.GetEntries(date.StartOfDay(), date.EndOfDay());

        public Task<bool> RateExerciseEntry(Guid entryId, Domain.Health.SessionRating? rating) =>
            _trackingRepository.RateExercise(entryId, rating);

        private async Task SaveAsync(TimeSeriesEntry entry)
        {
            if (!await _trackingRepository.Add(entry))
                throw new InvalidOperationException("The entry could not be saved.");
        }

        private DateTime TimestampFor(DateTime? day)
        {
            var now = _clock.GetLocalNow().DateTime;
            return day is { } d && d.Date != now.Date ? d.Date.AddHours(12) : now;
        }
    }
}
