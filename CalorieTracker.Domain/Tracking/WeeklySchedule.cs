namespace CalorieTracker.Domain.Tracking;

public class WeeklySchedule
{
    public Guid    Id          { get; set; } = Guid.NewGuid();
    public string  Name        { get; set; }
    public string? Description { get; set; }

    public Dictionary<DayOfWeek, decimal> DailyGoals { get; set; } = new();

    public WeeklySchedule(string name, string? description = null,
                          IEnumerable<decimal>? targets = null)
    {
        Name = name;
        Description = description;

        var values = (targets ?? Enumerable.Empty<decimal>())
            .Take(7)
            .Concat(Enumerable.Repeat(0m, 7))
            .Take(7)
            .ToArray();

        for (var i = 0; i < 7; i++)
        {
            var day = (DayOfWeek)(((int)DayOfWeek.Monday + i) % 7);
            DailyGoals[day] = values[i];
        }
    }

    public DailyGoal? GetDailyGoal(DateOnly date) =>
        DailyGoals.TryGetValue(date.DayOfWeek, out var target)
            ? new DailyGoal(date, target)
            : null;
}
