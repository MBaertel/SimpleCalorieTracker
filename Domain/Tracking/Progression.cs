namespace Domain.Tracking
{
    /// <summary>
    /// How a planned session gets harder week by week, counted from <see cref="StartsOn"/>.
    /// Strength: reps climb to <see cref="MaxReps"/>, then the session moves up a step (an extra set up to
    /// <see cref="MaxSets"/>, or more weight when a weight is set) and reps start over.
    /// Timed work (cardio, holds): the duration grows by a percentage a week up to <see cref="MaxMinutes"/>.
    /// </summary>
    public sealed record Progression(
        DateTime StartsOn,
        decimal RepsPerWeek,
        decimal DurationPercentPerWeek,
        int? MaxReps,
        int? MaxSets,
        int? MaxMinutes,
        decimal WeightPercentPerStep = 2.5m)
    {
        /// <summary>Whole weeks since the start (0 in the first week).</summary>
        public int WeekOf(DateTime date) => Math.Max(0, (int)Math.Floor((date.Date - StartsOn.Date).TotalDays / 7));
    }
}
