using CalorieTracker.Domain.Tracking;

namespace CalorieTracker.Domain.Repositories;

public interface IScheduleRepository
{
    Task<WeeklySchedule?> GetSchedule(Guid scheduleId,CancellationToken ct = default);
    Task<IEnumerable<WeeklySchedule>> GetSchedules(CancellationToken ct = default);
    Task SaveScheduleAsync(WeeklySchedule schedule, CancellationToken ct = default);
}
