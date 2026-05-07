namespace CalorieTracker.Application.Foods;

public record SearchFoodsQuery(string? Name = null, string? Barcode = null);