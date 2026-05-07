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
        Name        = name;
        Description = description;

        if (targets is null) return;

        var arr = targets.ToArray();
        for (var i = 0; i < arr.Length && i <= 6; i++)
            DailyGoals.Add((DayOfWeek)i, arr[i]);
    }

    public DailyGoal? GetDailyGoal(DateOnly date) =>
        DailyGoals.TryGetValue(date.DayOfWeek, out var target)
            ? new DailyGoal(date, target)
            : null;
}
