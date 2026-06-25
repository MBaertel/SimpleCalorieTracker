namespace CalorieTracker.Infrastructure.FoodResolution;

public record FoodQuery(string? Barcode = null, string? Name = null,int? maxCount = null);