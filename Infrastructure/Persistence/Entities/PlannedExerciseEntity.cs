using Domain.Tracking;

namespace Infrastructure.Persistence.Entities
{
    internal class PlannedExerciseEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        /// <summary>Bit n set = planned on (DayOfWeek)n.</summary>
        public int DaysMask { get; set; }
        public int? DurationMinutes { get; set; }
        public decimal? EstimatedCalories { get; set; }
        public int? Sets { get; set; }
        public int? Reps { get; set; }
        public decimal? WeightKg { get; set; }
        public Guid? ExerciseId { get; set; }
        public bool IsGenerated { get; set; }
        // Progression, flattened; null start = no progression.
        public DateTime? ProgressionStartsOn { get; set; }
        public decimal ProgressionRepsPerWeek { get; set; }
        public decimal ProgressionDurationPercentPerWeek { get; set; }
        public int? ProgressionMaxReps { get; set; }
        public int? ProgressionMaxSets { get; set; }
        public int? ProgressionMaxMinutes { get; set; }
        public decimal ProgressionWeightPercentPerStep { get; set; }
        public bool ProgressionByFeedback { get; set; }
        public int ProgressionLevel { get; set; }

        public PlannedExercise ToDomain() =>
            new(Id, Name, Enum.GetValues<DayOfWeek>().Where(d => (DaysMask & (1 << (int)d)) != 0))
            {
                DurationMinutes = DurationMinutes,
                EstimatedCalories = EstimatedCalories,
                Sets = Sets,
                Reps = Reps,
                WeightKg = WeightKg,
                ExerciseId = ExerciseId,
                IsGenerated = IsGenerated,
                Progression = ProgressionStartsOn is { } start
                    ? new Progression(start, ProgressionRepsPerWeek, ProgressionDurationPercentPerWeek,
                        ProgressionMaxReps, ProgressionMaxSets, ProgressionMaxMinutes, ProgressionWeightPercentPerStep,
                        ProgressionByFeedback, ProgressionLevel)
                    : null,
            };

        public void CopyFrom(PlannedExercise exercise)
        {
            Id = exercise.Id;
            Name = exercise.Name;
            DaysMask = exercise.Days.Aggregate(0, (mask, d) => mask | (1 << (int)d));
            DurationMinutes = exercise.DurationMinutes;
            EstimatedCalories = exercise.EstimatedCalories;
            Sets = exercise.Sets;
            Reps = exercise.Reps;
            WeightKg = exercise.WeightKg;
            ExerciseId = exercise.ExerciseId;
            IsGenerated = exercise.IsGenerated;
            var p = exercise.Progression;
            ProgressionStartsOn = p?.StartsOn;
            ProgressionRepsPerWeek = p?.RepsPerWeek ?? 0;
            ProgressionDurationPercentPerWeek = p?.DurationPercentPerWeek ?? 0;
            ProgressionMaxReps = p?.MaxReps;
            ProgressionMaxSets = p?.MaxSets;
            ProgressionMaxMinutes = p?.MaxMinutes;
            ProgressionWeightPercentPerStep = p?.WeightPercentPerStep ?? 0;
            ProgressionByFeedback = p?.ByFeedback ?? false;
            ProgressionLevel = p?.Level ?? 0;
        }
    }
}
