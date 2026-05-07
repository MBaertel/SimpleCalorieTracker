using CalorieTracker.Domain.Tracking;

namespace CalorieTracker.Infrastructure.Persistence.Entities;

internal class ScheduleEntity
{
    public Guid             Id          { get; set; }
    public string           Name        { get; set; } = string.Empty;
    public string           Description { get; set; } = string.Empty;
    public long             SaveOrder   { get; set; } = DateTimeOffset.UtcNow.Ticks;
    public List<ScheduleEntry> Targets  { get; set; } = [];

    public WeeklySchedule ToDomain()
    {
        var schedule = new WeeklySchedule(Name, Description);
        foreach (var t in Targets)
            schedule.DailyGoals[t.Day] = t.Target;
        return schedule;
    }
}
