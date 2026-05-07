using CalorieTracker.Domain.Repositories;
using CalorieTracker.Domain.Tracking;

namespace CalorieTracker.Infrastructure.Services.Repositories.Mocking;

public class MockTrackingRepository : ITrackingRepository
{
    private readonly List<IntakeEntry>   _intake   = [];
    private readonly List<ExerciseEntry> _exercise = [];
    private readonly List<WeightEntry>   _weight   = [];

    public Task<IReadOnlyList<IntakeEntry>> GetIntakeForDateAsync(
        DateOnly date, CancellationToken ct = default)
    {
        var start = date.ToDateTime(TimeOnly.MinValue);
        var end   = date.ToDateTime(TimeOnly.MaxValue);
        IReadOnlyList<IntakeEntry> result = _intake
            .Where(x => x.Timestamp >= start && x.Timestamp <= end).ToList();
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<ExerciseEntry>> GetExerciseForDateAsync(
        DateOnly date, CancellationToken ct = default)
    {
        var start = date.ToDateTime(TimeOnly.MinValue);
        var end   = date.ToDateTime(TimeOnly.MaxValue);
        IReadOnlyList<ExerciseEntry> result = _exercise
            .Where(x => x.Timestamp >= start && x.Timestamp <= end).ToList();
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<WeightEntry>> GetWeightHistoryAsync(
        DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end   = to.ToDateTime(TimeOnly.MaxValue);
        IReadOnlyList<WeightEntry> result = _weight
            .Where(x => x.Timestamp >= start && x.Timestamp <= end).ToList();
        return Task.FromResult(result);
    }

    public Task AddIntakeAsync(IntakeEntry entry, CancellationToken ct = default)
    {
        _intake.Add(entry);
        return Task.CompletedTask;
    }

    public Task AddExerciseAsync(ExerciseEntry entry, CancellationToken ct = default)
    {
        _exercise.Add(entry);
        return Task.CompletedTask;
    }

    public Task AddWeightAsync(WeightEntry entry, CancellationToken ct = default)
    {
        _weight.Add(entry);
        return Task.CompletedTask;
    }
}
