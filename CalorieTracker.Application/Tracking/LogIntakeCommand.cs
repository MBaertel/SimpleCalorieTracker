namespace CalorieTracker.Application.Tracking;

public record LogIntakeCommand(
    decimal   AmountGrams,
    decimal? CaloriesConsumed = null,
    Guid? ConsumableId = null,
    DateTime? Timestamp = null,
    string? note = null
);