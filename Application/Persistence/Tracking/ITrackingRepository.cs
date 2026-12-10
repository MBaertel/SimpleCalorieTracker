using Domain.Tracking;

namespace ApplicationLibrary.Persistence.Tracking
{
    /// <summary>
    /// Write side for time-series entries (intake, exercise, weight).
    /// For reads use <see cref="ITrackingQueries"/>.
    /// </summary>
    public interface ITrackingRepository
    {
        Task<bool> Add(TimeSeriesEntry entry);
        /// <summary>Deletes the entry with the entry's <see cref="TimeSeriesEntry.Id"/>.</summary>
        Task<bool> Delete(TimeSeriesEntry entry);
    }
}
