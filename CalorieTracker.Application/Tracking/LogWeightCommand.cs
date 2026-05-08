namespace CalorieTracker.Application.Tracking;

public record LogWeightCommand(
    decimal   WeightKg,
    DateTime? Timestamp = null,
    string? note = null
);