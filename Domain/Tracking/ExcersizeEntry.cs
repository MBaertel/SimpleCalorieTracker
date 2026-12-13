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
        /// <summary>How the user said it went, if they rated it.</summary>
        public Domain.Health.SessionRating? Rating { get; set; }

        // What was actually done in a planned session, when the user entered it (minutes are in DurationMinutes).
        public int? Sets { get; set; }
        public int? Reps { get; set; }
        public decimal? WeightKg { get; set; }

        /// <summary>The amounts done, or null when none were entered.</summary>
        public SessionResult? Result => Sets == null && Reps == null && WeightKg == null ? null : new SessionResult(Sets, Reps, WeightKg);
    }
}
