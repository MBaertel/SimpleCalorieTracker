using CalorieTracker.Domain.Repositories;
using CalorieTracker.Domain.Tracking;

namespace CalorieTracker.Application.Goals;

public class GoalService(IScheduleRepository schedules) : IGoalService
{
    public async Task<DailyGoal?> GetGoalForDateAsync(DateOnly date, CancellationToken ct = default)
    {
        var schedule = await schedules.GetActiveScheduleAsync(ct);
        return schedule?.GetDailyGoal(date);
    }

    public Task SaveScheduleAsync(WeeklySchedule schedule, CancellationToken ct = default) =>
        schedules.SaveScheduleAsync(schedule, ct);
}