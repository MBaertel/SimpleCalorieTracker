namespace Domain.Tracking
{
    /// <summary>
    /// What was actually done in a planned session, e.g. 3 × 8 at 40 kg or 25 min. Amounts left out count as planned.
    /// </summary>
    public sealed record SessionResult(int? Sets = null, int? Reps = null, decimal? WeightKg = null, int? Minutes = null)
    {
        /// <summary>The amounts left out filled in from the plan.</summary>
        public SessionResult Over(PlannedExercise planned) => new(
            Sets ?? planned.Sets,
            Reps ?? planned.Reps,
            WeightKg ?? planned.WeightKg,
            Minutes ?? (planned.Sets == null ? planned.DurationMinutes : null));

        /// <summary>
        /// How much of the planned work this was: 1 = as planned. Strength compares sets × reps (× weight, if planned);
        /// timed sessions compare minutes.
        /// </summary>
        public decimal ShareOf(PlannedExercise planned)
        {
            var done = Over(planned);
            if (planned.Sets is { } sets && sets > 0)
            {
                // Weight only counts when the plan has one (bodyweight sessions with a weight added aren't "more").
                var weighted = planned.WeightKg is > 0;
                decimal Work(int? s, int? r, decimal? kg) => (s ?? 0) * (r ?? 1) * (weighted && kg is > 0 ? kg.Value : 1);
                var plannedWork = Work(sets, planned.Reps, planned.WeightKg);
                return plannedWork > 0 ? Work(done.Sets, done.Reps, done.WeightKg) / plannedWork : 1;
            }
            return planned.DurationMinutes is { } minutes && minutes > 0 && done.Minutes is { } actual ? (decimal)actual / minutes : 1;
        }

        /// <summary>Less than planned (-1), as planned (0) or more (1).</summary>
        public int CompareTo(PlannedExercise planned) => Math.Sign(ShareOf(planned) - 1);
    }
}
