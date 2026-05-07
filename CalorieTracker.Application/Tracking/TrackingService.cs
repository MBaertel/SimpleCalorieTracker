using CalorieTracker.Application.Common;
using CalorieTracker.Application.Common.Events;
using CalorieTracker.Domain.Repositories;
using CalorieTracker.Domain.Tracking;
using CalorieTracker.Domain.Types;

namespace CalorieTracker.Application.Tracking;

public class TrackingService(
    ITrackingRepository   tracking,
    IConsumableRepository consumables,
    IScheduleRepository   schedules,
    IEventBus             eventBus) : ITrackingService
{
    public async Task LogIntakeAsync(LogIntakeCommand command, CancellationToken ct = default)
    {
        var consumable = await consumables.GetByIdAsync(command.ConsumableId, ct);
        var calories   = consumable?.GetNutrition(command.AmountGrams).Calories;

        var entry = new IntakeEntry
        {
            Timestamp        = command.Timestamp ?? DateTime.UtcNow,
            ConsumableId     = command.ConsumableId,
            AmountGrams      = command.AmountGrams,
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
        };

        await tracking.AddWeightAsync(entry, ct);
        await eventBus.PublishAsync(new WeightLogged(entry), ct);
    }

    public async Task<DailySummaryDto> GetDailySummaryAsync(
        GetDailySummaryQuery query, CancellationToken ct = default)
    {
        var intakeEntries   = await tracking.GetIntakeForDateAsync(query.Date, ct);
        var exerciseEntries = await tracking.GetExerciseForDateAsync(query.Date, ct);
        var schedule        = await schedules.GetActiveScheduleAsync(ct);

        var entryDtos    = new List<IntakeEntryDto>(intakeEntries.Count);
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
                    totalIntake += nutrition.Value;
                }
            }

            entryDtos.Add(new IntakeEntryDto(
                entry.Timestamp, entry.ConsumableId, name, entry.AmountGrams, nutrition));
        }

        var caloriesBurned = exerciseEntries.Sum(x => x.CaloriesBurned);

        return new DailySummaryDto(
            Date:           query.Date,
            TotalIntake:    totalIntake,
            CaloriesBurned: caloriesBurned,
            NetCalories:    totalIntake.Calories - caloriesBurned,
            Goal:           schedule?.GetDailyGoal(query.Date),
            Entries:        entryDtos);
    }
}