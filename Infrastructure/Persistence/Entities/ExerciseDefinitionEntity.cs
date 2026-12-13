using Domain.Health;

namespace Infrastructure.Persistence.Entities
{
    internal class ExerciseDefinitionEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ExerciseCategory Category { get; set; }
        public int MuscleGroups { get; set; }
        public decimal Met { get; set; }
        public bool IsFavourite { get; set; }
        public bool IsBuiltIn { get; set; }
        public int Equipment { get; set; }
        public int Stresses { get; set; }
        public bool IsIntervals { get; set; }
        public int Stretches { get; set; }
        public bool IsPosture { get; set; }
        public int? DefaultSets { get; set; }
        public int? DefaultReps { get; set; }
        public int? DefaultMinutes { get; set; }
        /// <summary>Preference order: built-ins keep their catalogue order, user exercises come after.</summary>
        public int SortOrder { get; set; }

        public ExerciseDefinition ToDomain() =>
            new(Id, Name, Category, (MuscleGroups)MuscleGroups, Met, IsBuiltIn)
            {
                IsFavourite = IsFavourite,
                DefaultSets = DefaultSets,
                DefaultReps = DefaultReps,
                DefaultMinutes = DefaultMinutes,
                Equipment = (Equipment)Equipment,
                Stresses = (Limitations)Stresses,
                IsIntervals = IsIntervals,
                Stretches = (MobilityAreas)Stretches,
                IsPosture = IsPosture,
            };

        /// <summary>Copies everything the user may change (not the id, origin or order).</summary>
        public void CopyFrom(ExerciseDefinition exercise)
        {
            Name = exercise.Name;
            Category = exercise.Category;
            MuscleGroups = (int)exercise.MuscleGroups;
            Met = exercise.Met;
            IsFavourite = exercise.IsFavourite;
            DefaultSets = exercise.DefaultSets;
            DefaultReps = exercise.DefaultReps;
            DefaultMinutes = exercise.DefaultMinutes;
            Equipment = (int)exercise.Equipment;
            Stresses = (int)exercise.Stresses;
            IsIntervals = exercise.IsIntervals;
            Stretches = (int)exercise.Stretches;
            IsPosture = exercise.IsPosture;
        }

        public static ExerciseDefinitionEntity From(ExerciseDefinition exercise, int sortOrder)
        {
            var entity = new ExerciseDefinitionEntity { Id = exercise.Id, IsBuiltIn = exercise.IsBuiltIn, SortOrder = sortOrder };
            entity.CopyFrom(exercise);
            return entity;
        }
    }
}
