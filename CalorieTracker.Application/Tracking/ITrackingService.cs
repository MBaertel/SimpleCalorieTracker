namespace CalorieTracker.Application.Tracking;

public interface ITrackingService
{
    Task LogIntakeAsync(LogIntakeCommand command, CancellationToken ct = default);
    Task LogExerciseAsync(LogExerciseCommand command, CancellationToken ct = default);
    Task LogWeightAsync(LogWeightCommand command, CancellationToken ct = default);
    Task<DailySummaryDto> GetDailySummaryAsync(GetDailySummaryQuery query, CancellationToken ct = default);
}