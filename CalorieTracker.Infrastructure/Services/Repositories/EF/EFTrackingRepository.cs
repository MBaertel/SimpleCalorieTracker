using CalorieTracker.Domain.Repositories;
using CalorieTracker.Domain.Tracking;
using CalorieTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CalorieTracker.Infrastructure.Services.Repositories.EF;

public class EFTrackingRepository(CalorieDbContext db) : ITrackingRepository
{
    public async Task<IReadOnlyList<IntakeEntry>> GetIntakeForDateAsync(
        DateOnly date, CancellationToken ct = default)
    {
        var start = date.ToDateTime(TimeOnly.MinValue);
        var end   = date.ToDateTime(TimeOnly.MaxValue);
        return await db.IntakeEntries
            .AsNoTracking()
            .Where(x => x.Timestamp >= start && x.Timestamp <= end)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ExerciseEntry>> GetExerciseForDateAsync(
        DateOnly date, CancellationToken ct = default)
    {
        var start = date.ToDateTime(TimeOnly.MinValue);
        var end   = date.ToDateTime(TimeOnly.MaxValue);
        return await db.ExerciseEntries
            .AsNoTracking()
            .Where(x => x.Timestamp >= start && x.Timestamp <= end)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<WeightEntry>> GetWeightHistoryAsync(
        DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end   = to.ToDateTime(TimeOnly.MaxValue);
        return await db.WeightEntries
            .AsNoTracking()
            .Where(x => x.Timestamp >= start && x.Timestamp <= end)
            .ToListAsync(ct);
    }

    public async Task AddIntakeAsync(IntakeEntry entry, CancellationToken ct = default)
    {
        db.IntakeEntries.Add(entry);
        await db.SaveChangesAsync(ct);
    }

    public async Task AddExerciseAsync(ExerciseEntry entry, CancellationToken ct = default)
    {
        db.ExerciseEntries.Add(entry);
        await db.SaveChangesAsync(ct);
    }

    public async Task AddWeightAsync(WeightEntry entry, CancellationToken ct = default)
    {
        db.WeightEntries.Add(entry);
        await db.SaveChangesAsync(ct);
    }
}
