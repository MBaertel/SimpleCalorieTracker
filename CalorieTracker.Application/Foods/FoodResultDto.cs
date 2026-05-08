using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Types;

namespace CalorieTracker.Application.Foods;

public record FoodResultDto(
    Consumable Consumable,
    bool IsExternal = false
);