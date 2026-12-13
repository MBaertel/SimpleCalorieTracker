namespace Domain.Health
{
    /// <summary>An exercise in the library the plan is built from; built-in or added by the user.</summary>
    public class ExerciseDefinition
    {
        public Guid Id { get; }
        public string Name { get; set; }
        public ExerciseCategory Category { get; set; }
        public MuscleGroups MuscleGroups { get; set; }
        /// <summary>Metabolic equivalent: kcal burned ≈ MET × kg × hours.</summary>
        public decimal Met { get; set; }
        public bool IsFavourite { get; set; }
        public bool IsBuiltIn { get; }
        /// <summary>Everything needed; None = bodyweight.</summary>
        public Equipment Equipment { get; set; }
        /// <summary>What it is hard on; left out for users with these limitations.</summary>
        public Limitations Stresses { get; set; }
        /// <summary>Short, hard intervals rather than steady work.</summary>
        public bool IsIntervals { get; set; }
        /// <summary>Areas a mobility exercise stretches.</summary>
        public MobilityAreas Stretches { get; set; }
        /// <summary>Good for posture: upper back, rear shoulders, core stability.</summary>
        public bool IsPosture { get; set; }

        // Defaults used when the plan schedules it.
        public int? DefaultSets { get; set; }
        public int? DefaultReps { get; set; }
        /// <summary>For cardio/mobility the session length, for holds (plank) the time per session.</summary>
        public int? DefaultMinutes { get; set; }

        public ExerciseDefinition(Guid id, string name, ExerciseCategory category, MuscleGroups muscleGroups, decimal met, bool isBuiltIn = false)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A name is required.", nameof(name));
            if (met <= 0) throw new ArgumentOutOfRangeException(nameof(met), "MET must be positive.");

            Id = id;
            Name = name.Trim();
            Category = category;
            MuscleGroups = muscleGroups;
            Met = met;
            IsBuiltIn = isBuiltIn;
        }

        public bool Works(MuscleGroups groups) => (MuscleGroups & groups) != 0;

        public bool StretchesAny(MobilityAreas areas) => (Stretches & areas) != 0;

        /// <summary>Doable with <paramref name="available"/> equipment and safe for <paramref name="limitations"/>.</summary>
        public bool SuitsUser(Equipment available, Limitations limitations) =>
            (Equipment & ~available) == 0 && (Stresses & limitations) == 0;

        /// <summary>A typical MET for a category, used when the user adds an exercise without one.</summary>
        public static decimal DefaultMet(ExerciseCategory category) => category switch
        {
            ExerciseCategory.Cardio => 7m,
            ExerciseCategory.Strength => 5m,
            _ => 2.5m,
        };
    }
}
