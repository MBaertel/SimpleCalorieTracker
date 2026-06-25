using CalorieTracker.Application.Common;
using CalorieTracker.Application.Common.Events;
using CalorieTracker.Application.Goals;
using CalorieTracker.Domain.Repositories;
using CalorieTracker.Domain.Tracking;
using CalorieTracker.Domain.Types;

namespace CalorieTracker.Application.Tracking;

public class TrackingService(
    ITrackingRepository   tracking,
    IConsumableRepository consumables,
    IScheduleRepository   schedules,
    IEventBus             eventBus,
    IGoalService          goalService) : ITrackingService
{
    public async Task LogIntakeAsync(LogIntakeCommand command, CancellationToken ct = default)
    {
        if (command.CaloriesConsumed == null && command.ConsumableId == null)
            throw new ArgumentNullException("CaloriesConsumed or ConsumableId must be set.");

            var calories = command.CaloriesConsumed;
        if(command.ConsumableId.HasValue && command.AmountGrams.HasValue)
        {
            var consumable = await consumables.GetByIdAsync(command.ConsumableId.Value, ct);
            calories = consumable?.GetNutrition(command.AmountGrams.Value).Calories;
        }

        var entry = new IntakeEntry
        {
            Timestamp        = command.Timestamp ?? DateTime.UtcNow,
            ConsumableId     = command.ConsumableId,
            AmountGrams      = command.AmountGrams,
            Note             = command.note,
            CaloriesConsumed = calories,
        };

        await tracking.AddIntakeAsync(entry, ct);
        await eventBus.PublishAsync(new IntakeLogged(entry), ct);
    }

    public async Task LogExerciseAsync(LogExerciseCommand command, CancellationToken ct = default)
    {
        var entry = new ExerciseEntry
        {
            Timestamp      = command.Timestamp ?? DateTime.UtcNow,
            CaloriesBurned = command.CaloriesBurned,
            Note           = command.Description,
        };

        await tracking.AddExerciseAsync(entry, ct);
        await eventBus.PublishAsync(new ExerciseLogged(entry), ct);
    }

    public async Task LogWeightAsync(LogWeightCommand command, CancellationToken ct = default)
    {
        var entry = new WeightEntry
        {
            Timestamp = command.Timestamp ?? DateTime.UtcNow,
            WeightKg  = command.WeightKg,
            Note = command.note,
        };

        await tracking.AddWeightAsync(entry, ct);
        await eventBus.PublishAsync(new WeightLogged(entry), ct);
    }

    public async Task<DailySummary> GetDailySummaryAsync(
        GetDailySummaryQuery query, CancellationToken ct = default)
    {
        var intakeEntries   = await tracking.GetIntakeForDateAsync(query.Date, ct);
        var exerciseEntries = await tracking.GetExerciseForDateAsync(query.Date, ct);
        var goal        = await goalService.GetGoalForDateAsync(query.Date, ct);

        var entries    = new List<TimeSeriesEntry>();
        var totalIntake  = new Nutrition();

        foreach (var entry in intakeEntries)
        {
            Nutrition? nutrition = null;
            string?    name      = null;

            if (entry.ConsumableId.HasValue && entry.AmountGrams.HasValue)
            {
                var consumable = await consumables.GetByIdAsync(entry.ConsumableId.Value, ct);
                if (consumable is not null)
                {
                    name      = consumable.Name;
                    nutrition = consumable.GetNutrition(entry.AmountGrams.Value);
                }

            }
            if (entry.CaloriesConsumed.HasValue && nutrition == null)
            {
                nutrition = new Nutrition(entry.CaloriesConsumed.Value, 0, 0, 0, 0, 0, 0);
            }

            totalIntake += nutrition.Value;
            entries.Add(entry);
        }

        var caloriesBurned = exerciseEntries.Sum(x => x.CaloriesBurned);
        entries.AddRange(exerciseEntries);

        return new DailySummary(
            Date:           query.Date,
            TotalIntake:    totalIntake,
            CaloriesBurned: caloriesBurned,
            NetCalories:    totalIntake.Calories - caloriesBurned,
            Goal:           goal,
            Entries:        entries);
    }
}