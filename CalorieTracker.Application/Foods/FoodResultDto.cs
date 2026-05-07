using CalorieTracker.Domain.Types;

namespace CalorieTracker.Application.Foods;

public record FoodResultDto(
    Guid     Id,
    string   Name,
    string?  Description,
    Nutrition NutritionPer100g,
    string?  Barcode,
    bool     IsExternal = false
);