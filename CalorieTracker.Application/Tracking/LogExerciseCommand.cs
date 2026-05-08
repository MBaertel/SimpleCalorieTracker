namespace CalorieTracker.Application.Tracking;

public record LogExerciseCommand(
    decimal   CaloriesBurned,
    string?   Description = null,
    DateTime? Timestamp   = null,
    string? note = null
);