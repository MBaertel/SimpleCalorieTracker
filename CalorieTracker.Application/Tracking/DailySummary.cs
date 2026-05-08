using CalorieTracker.Domain.Tracking;
using CalorieTracker.Domain.Types;

namespace CalorieTracker.Application.Tracking;

public record DailySummary(
    DateOnly                    Date,
    Nutrition                   TotalIntake,
    decimal                     CaloriesBurned,
    decimal                     NetCalories,
    DailyGoal?                  Goal,
    IReadOnlyList<TimeSeriesEntry> Entries
);