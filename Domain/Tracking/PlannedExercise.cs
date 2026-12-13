namespace Domain.Tracking
{
    /// <summary>
    /// A recurring session of the weekly exercise plan, e.g. "Cycling, 30 min" on Mon/Wed/Fri
    /// or "Squats, 3 × 10 @ 60 kg" on Tuesdays.
    /// </summary>
    public class PlannedExercise
    {
        public Guid Id { get; }
        public string Name { get; set; }
        public ISet<DayOfWeek> Days { get; }

        // Cardio-style details
        public int? DurationMinutes { get; set; }
        public decimal? EstimatedCalories { get; set; }

        // Strength-style details
        public int? Sets { get; set; }
        public int? Reps { get; set; }
        public decimal? WeightKg { get; set; }

        /// <summary>The library exercise this session is based on, if any.</summary>
        public Guid? ExerciseId { get; set; }

        /// <summary>
        /// Created by the health plan. Rebuilding the plan replaces generated sessions;
        /// sessions the user added or edited are kept.
        /// </summary>
        public bool IsGenerated { get; set; }

        /// <summary>How the session gets harder over time; null = the same every week.</summary>
        public Progression? Progression { get; set; }

        /// <summary>
        /// The session as it should be done on <paramref name="date"/>, with progression applied.
        /// The stored values are week one; this returns a copy (same id) and never changes this instance.
        /// </summary>
        public PlannedExercise AsOf(DateTime date)
        {
            var copy = new PlannedExercise(Id, Name, Days)
            {
                DurationMinutes = DurationMinutes,
                EstimatedCalories = EstimatedCalories,
                Sets = Sets,
                Reps = Reps,
                WeightKg = WeightKg,
                ExerciseId = ExerciseId,
                IsGenerated = IsGenerated,
                Progression = Progression,
            };
            if (Progression is not { } p) return copy;

            var week = p.StepsOn(date);
            if (week == 0) return copy;

            if (Reps is { } reps && p.MaxReps is { } maxReps && maxReps > reps && p.RepsPerWeek > 0)
            {
                // Reps climb from the base to the cap; each time they pass it, step up and start over.
                var gained = (int)Math.Floor(week * p.RepsPerWeek);
                var cycle = maxReps - reps + 1;
                var steps = gained / cycle;
                copy.Reps = reps + gained % cycle;
                if (WeightKg is { } kg)
                {
                    copy.WeightKg = Math.Round(kg * (decimal)Math.Pow(1 + (double)p.WeightPercentPerStep / 100, steps) * 2, MidpointRounding.AwayFromZero) / 2;
                }
                else if (Sets is { } sets)
                {
                    var maxSets = p.MaxSets ?? sets;
                    copy.Sets = Math.Min(sets + steps, maxSets);
                    // Out of sets to add: stay at the top of the rep range.
                    if (sets + steps > maxSets) copy.Reps = maxReps;
                }
                if (DurationMinutes is { } minutes && Sets is { } baseSets && baseSets > 0 && copy.Sets is { } newSets)
                    copy.DurationMinutes = (int)Math.Round((decimal)minutes * newSets / baseSets);
            }
            else if (DurationMinutes is { } minutes && p.DurationPercentPerWeek > 0)
            {
                var grown = (int)Math.Round(minutes * (1 + p.DurationPercentPerWeek / 100m * week));
                copy.DurationMinutes = p.MaxMinutes is { } max ? Math.Min(grown, Math.Max(max, minutes)) : grown;
            }

            // Calories follow the time spent.
            if (EstimatedCalories is { } kcal && DurationMinutes is { } baseMinutes && baseMinutes > 0 && copy.DurationMinutes is { } now)
                copy.EstimatedCalories = Math.Round(kcal * now / baseMinutes);
            return copy;
        }

        public PlannedExercise(Guid id, string name, IEnumerable<DayOfWeek> days)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A name is required.", nameof(name));

            Id = id;
            Name = name.Trim();
            Days = new HashSet<DayOfWeek>(days);
        }

        public bool IsPlannedOn(DateTime date) => Days.Contains(date.DayOfWeek);
    }
}
