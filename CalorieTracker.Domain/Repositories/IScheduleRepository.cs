using CalorieTracker.Domain.Tracking;

namespace CalorieTracker.Domain.Repositories;

public interface IScheduleRepository
{
    Task<WeeklySchedule?> GetActiveScheduleAsync(CancellationToken ct = default);
    Task SaveScheduleAsync(WeeklySchedule schedule, CancellationToken ct = default);
}
