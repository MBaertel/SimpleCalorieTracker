using CalorieTracker.Domain.Types;

namespace CalorieTracker.Application.Foods;

public record AddFoodCommand(
    string    Name,
    string?   Description,
    Nutrition NutritionPer100g,
    string?   Barcode = null
);