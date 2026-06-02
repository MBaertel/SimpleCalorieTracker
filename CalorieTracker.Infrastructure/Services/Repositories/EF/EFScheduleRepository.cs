using CalorieTracker.Domain.Repositories;
using CalorieTracker.Domain.Tracking;
using CalorieTracker.Infrastructure.Persistence;
using CalorieTracker.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace CalorieTracker.Infrastructure.Services.Repositories.EF;

public class EFScheduleRepository(CalorieDbContext db) : IScheduleRepository
{
    public async Task<WeeklySchedule?> GetSchedule(Guid scheduleId,CancellationToken ct = default)
    {
        var entity = await db.Schedules
            .Include(x => x.Targets)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == scheduleId,ct);

        return entity?.ToDomain();
    }

    public async Task<IEnumerable<WeeklySchedule>> GetSchedules(CancellationToken ct = default)
    {
        var entities = await db.Schedules
            .Include(x => x.Targets)
            .AsNoTracking()
            .ToListAsync();

        return entities.Select(x => x.ToDomain());
    }

    public async Task SaveScheduleAsync(WeeklySchedule schedule, CancellationToken ct = default)
    {
        var existing = await db.Schedules
            .Include(x => x.Targets)
            .FirstOrDefaultAsync(x => x.Id == schedule.Id, ct);

        if (existing is null)
        {
            db.Add(ToEntity(schedule));
        }
        else
        {
            existing.Name        = schedule.Name;
            existing.Description = schedule.Description ?? string.Empty;

            var keepDays = schedule.DailyGoals.Keys.ToHashSet();
            foreach (var stale in existing.Targets.Where(t => !keepDays.Contains(t.Day)).ToList())
                existing.Targets.Remove(stale);

            foreach (var kvp in schedule.DailyGoals)
            {
                var entry = existing.Targets.FirstOrDefault(t => t.Day == kvp.Key);
                if (entry is not null)
                    entry.Target = kvp.Value;
                else
                    existing.Targets.Add(new ScheduleEntry
                    {
                        Day        = kvp.Key,
                        ScheduleId = schedule.Id,
                        Target     = kvp.Value
                    });
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static ScheduleEntity ToEntity(WeeklySchedule schedule)
    {
        var entity = new ScheduleEntity
        {
            Id          = schedule.Id,
            Name        = schedule.Name,
            Description = schedule.Description ?? string.Empty,
            Targets     = []
        };

        foreach (var kvp in schedule.DailyGoals)
            entity.Targets.Add(new ScheduleEntry
            {
                Day        = kvp.Key,
                ScheduleId = schedule.Id,
                Target     = kvp.Value
            });

        return entity;
    }
}
