namespace Domain.Tracking
{
    public abstract class TimeSeriesEntry
    {
        /// <summary>Identity; timestamps are not unique (two things can be logged in the same instant).</summary>
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime Timestamp { get; set; }
        public string Note { get; set; } = string.Empty;
    }
}
