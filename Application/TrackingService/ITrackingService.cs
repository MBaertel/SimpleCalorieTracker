using Domain.Foods;
using Domain.Tracking;

namespace ApplicationLibrary.TrackingService
{
    /// <summary>
    /// Logs things that happened. Entries are timestamped now when <paramref name="day"/> is today
    /// or omitted, otherwise at midday of that day (for logging into a past day).
    /// Every write publishes the matching event.
    /// </summary>
    public interface ITrackingService
    {
        /// <summary>Logs <paramref name="grams"/> of a food or meal, snapshotting its nutrition.</summary>
        Task<IntakeEntry> AddIntakeEntry(Consumable consumable, decimal grams, string? note = null, DateTime? day = null);

        /// <summary>Logs calories without a food ("quick kcal").</summary>
        Task<IntakeEntry> AddIntakeEntry(decimal calories, string? note = null, DateTime? day = null);

        Task<ExcersizeEntry> AddExerciseEntry(string name, decimal caloriesBurned, int? durationMinutes = null,
            Guid? plannedExerciseId = null, DateTime? day = null, Domain.Health.SessionRating? rating = null, SessionResult? result = null);

        /// <summary>Sets or clears how a logged exercise went. False if there is no such entry.</summary>
        Task<bool> RateExerciseEntry(Guid entryId, Domain.Health.SessionRating? rating);

        Task<WeightEntry> AddWeightEntry(decimal weightKg, DateTime? day = null);

        Task<SupplementEntry> AddSupplementEntry(Supplement supplement, decimal doses = 1, DateTime? day = null);

        /// <summary>Sets the step count for a day, replacing an earlier count for that day.</summary>
        Task<StepsEntry> SetSteps(DateTime day, int steps);

        Task<bool> DeleteEntry(TimeSeriesEntry entry);

        Task<IEnumerable<TimeSeriesEntry>> GetTimeSeriesEntries(DateTime date);
    }
}
