namespace CalorieTracker.Application.Tracking;

public record LogIntakeCommand(
    Guid      ConsumableId,
    decimal   AmountGrams,
    DateTime? Timestamp = null
);