using Domain.Tracking;

namespace ApplicationLibrary.Persistence.Tracking
{
    /// <summary>
    /// Read side for time-series entries. Ranges are inclusive on both ends.
    /// </summary>
    public interface ITrackingQueries
    {
        /// <summary>All entry types in the range, ordered by timestamp.</summary>
        Task<IReadOnlyList<TimeSeriesEntry>> GetEntries(DateTime start, DateTime end);

        /// <summary>Calories consumed and burned in the range, without loading full entries.</summary>
        Task<CalorieTotals> GetCalorieTotals(DateTime start, DateTime end);
    }

    public record CalorieTotals(decimal Consumed, decimal Burned);
}
