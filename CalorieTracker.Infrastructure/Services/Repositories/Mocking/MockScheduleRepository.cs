using CalorieTracker.Domain.Repositories;
using CalorieTracker.Domain.Tracking;

namespace CalorieTracker.Infrastructure.Services.Repositories.Mocking;

public class MockScheduleRepository : IScheduleRepository
{
    private WeeklySchedule? _active;

    public Task<WeeklySchedule?> GetActiveScheduleAsync(CancellationToken ct = default) =>
        Task.FromResult(_active);

    public Task<WeeklySchedule?> GetSchedule(Guid scheduleId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<IEnumerable<WeeklySchedule>> GetSchedules(CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task SaveScheduleAsync(WeeklySchedule schedule, CancellationToken ct = default)
    {
        _active = schedule;
        return Task.CompletedTask;
    }
}
