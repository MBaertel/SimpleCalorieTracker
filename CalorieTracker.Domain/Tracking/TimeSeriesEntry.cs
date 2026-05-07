namespace CalorieTracker.Domain.Tracking;

public abstract class TimeSeriesEntry
{
    public DateTime Timestamp { get; set; }
    public string?  Note      { get; set; }
}
