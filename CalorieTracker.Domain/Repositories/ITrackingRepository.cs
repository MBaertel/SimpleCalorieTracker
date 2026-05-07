using CalorieTracker.Domain.Tracking;

namespace CalorieTracker.Domain.Repositories;

public interface ITrackingRepository
{
    Task<IReadOnlyList<IntakeEntry>>   GetIntakeForDateAsync(DateOnly date, CancellationToken ct = default);
    Task<IReadOnlyList<ExerciseEntry>> GetExerciseForDateAsync(DateOnly date, CancellationToken ct = default);
    Task<IReadOnlyList<WeightEntry>>   GetWeightHistoryAsync(DateOnly from, DateOnly to, CancellationToken ct = default);
    Task AddIntakeAsync(IntakeEntry entry, CancellationToken ct = default);
    Task AddExerciseAsync(ExerciseEntry entry, CancellationToken ct = default);
    Task AddWeightAsync(WeightEntry entry, CancellationToken ct = default);
}
