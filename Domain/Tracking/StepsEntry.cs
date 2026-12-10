namespace Domain.Tracking
{
    /// <summary>Step count for one whole day (Timestamp is the day). At most one per day.</summary>
    public class StepsEntry : TimeSeriesEntry
    {
        public int Steps { get; set; }
    }
}
