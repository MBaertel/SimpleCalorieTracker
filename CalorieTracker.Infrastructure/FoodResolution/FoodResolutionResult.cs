using CalorieTracker.Domain.Types;

namespace CalorieTracker.Infrastructure.FoodResolution;

public record FoodResolutionResult(
    string Name,
    Nutrition Nutrition,
    string? Barcode,
    string SourceProvider,
    DateTimeOffset ResolvedAt
);