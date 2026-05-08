using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Types;

namespace CalorieTracker.Infrastructure.FoodResolution;

public record FoodResolutionResult(
    Consumable Consumable,
    string SourceProvider,
    DateTimeOffset ResolvedAt
);