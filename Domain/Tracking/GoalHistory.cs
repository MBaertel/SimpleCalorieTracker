namespace Domain.Tracking
{
    /// <summary>The targets that applied from <see cref="EffectiveFrom"/> (a date) until the next snapshot.</summary>
    public sealed record GoalSnapshot(DateTime EffectiveFrom, UserGoals Goals);

    /// <summary>
    /// The user's targets over time, so each day is measured against the targets that applied on it.
    /// Days before the first snapshot have no targets.
    /// </summary>
    public sealed class GoalHistory
    {
        private readonly List<GoalSnapshot> _snapshots;

        public GoalHistory(IEnumerable<GoalSnapshot> snapshots)
        {
            _snapshots = snapshots
                .Select(x => x with { EffectiveFrom = x.EffectiveFrom.Date })
                .OrderBy(x => x.EffectiveFrom)
                .ToList();
        }

        public static GoalHistory Empty { get; } = new(Array.Empty<GoalSnapshot>());

        public IReadOnlyList<GoalSnapshot> Snapshots => _snapshots;

        /// <summary>The first day with targets, or null if none were ever set.</summary>
        public DateTime? StartsOn => _snapshots.Count > 0 ? _snapshots[0].EffectiveFrom : null;

        /// <summary>The targets that applied on <paramref name="day"/>, or null if there were none yet.</summary>
        public UserGoals? On(DateTime day)
        {
            UserGoals? result = null;
            foreach (var snapshot in _snapshots)
            {
                if (snapshot.EffectiveFrom > day.Date) break;
                result = snapshot.Goals;
            }
            return result;
        }

        /// <summary>The day's targets, or null when the day has no listed targets.</summary>
        public DailyGoal? ForDay(DateTime day) => On(day)?.ForDay(day);
    }
}
