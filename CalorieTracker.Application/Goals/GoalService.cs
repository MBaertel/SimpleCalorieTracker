using CalorieTracker.Application.Preferences;
using CalorieTracker.Domain.Repositories;
using CalorieTracker.Domain.Tracking;

namespace CalorieTracker.Application.Goals;

public class GoalService(IScheduleRepository schedules,IPreferenceManager preferences) : IGoalService
{
    public async Task<DailyGoal?> GetGoalForDateAsync(DateOnly date, CancellationToken ct = default)
    {
        var id = await preferences.GetActiveScheduleId();
        if(!id.HasValue || id == null) return null;
        
        var schedule = await schedules.GetSchedule(id.Value);
        if (schedule == null) return null;
        
        return schedule?.GetDailyGoal(date);
    }

    public Task SaveScheduleAsync(WeeklySchedule schedule, CancellationToken ct = default) =>
        schedules.SaveScheduleAsync(schedule, ct);
}