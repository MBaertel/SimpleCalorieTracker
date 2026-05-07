using CalorieTracker.Domain.Tracking;

namespace CalorieTracker.Application.Goals;

public interface IGoalService
{
    Task<DailyGoal?> GetGoalForDateAsync(DateOnly date, CancellationToken ct = default);
    Task SaveScheduleAsync(WeeklySchedule schedule, CancellationToken ct = default);
}