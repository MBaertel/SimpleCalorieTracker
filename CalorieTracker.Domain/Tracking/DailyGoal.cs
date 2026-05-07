namespace CalorieTracker.Domain.Tracking;

public class DailyGoal
{
    public DateOnly Date          { get; set; }
    public decimal  CalorieTarget { get; set; }

    public DailyGoal(DateOnly date, decimal calorieTarget)
    {
        Date          = date;
        CalorieTarget = calorieTarget;
    }
}
