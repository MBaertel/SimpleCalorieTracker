namespace CalorieTracker.Infrastructure.Persistence.Entities;

internal class ScheduleEntry
{
    public Guid      ScheduleId { get; set; }
    public DayOfWeek Day        { get; set; }
    public decimal   Target     { get; set; }
}
