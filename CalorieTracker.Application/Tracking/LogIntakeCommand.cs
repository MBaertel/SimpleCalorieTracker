namespace CalorieTracker.Application.Tracking;

public record LogIntakeCommand(
    decimal?   CaloriesConsumed,
    decimal? AmountGrams = null,
    Guid? ConsumableId = null,
    DateTime? Timestamp = null,
    string? note = null
);