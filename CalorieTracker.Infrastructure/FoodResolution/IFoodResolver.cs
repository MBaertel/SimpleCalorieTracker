using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.Infrastructure.FoodResolution;
public interface IFoodResolver
{
    Task<FoodResolutionResult?> ResolveAsync(FoodQuery query, CancellationToken ct);
}
