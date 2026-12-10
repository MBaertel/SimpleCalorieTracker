namespace Domain.Tracking
{
    public class ExcersizeEntry : TimeSeriesEntry
    {
        /// <summary>What was done, e.g. "Cycling, moderate".</summary>
        public string Name { get; set; } = string.Empty;
        public decimal CaloriesBurned { get; set; }
        /// <summary>Active time, counted towards the activity goal.</summary>
        public int? DurationMinutes { get; set; }
        /// <summary>Set when this entry completes a session of the exercise plan.</summary>
        public Guid? PlannedExerciseId { get; set; }
    }
}
