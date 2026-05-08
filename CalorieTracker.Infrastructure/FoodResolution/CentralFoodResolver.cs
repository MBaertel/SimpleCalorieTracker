using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.Infrastructure.FoodResolution
{
    public class CentralFoodResolver : IFoodResolver
    {
        private readonly List<IFoodProvider> _providers;
        private readonly IFoodResolutionCache _cache;

        public CentralFoodResolver(IEnumerable<IFoodProvider> providers,IFoodResolutionCache cache)
        {
            _providers = providers.OrderByDescending(x => x.Priority).ToList();
            _cache = cache;
        }

        public async Task<FoodResolutionResult?> ResolveAsync(FoodQuery query, CancellationToken ct)
        {
            var cacheResult = await _cache.GetAsync(query, ct);
            if(cacheResult != null) return cacheResult;

            foreach (var provider in _providers)
            {
                var providerResult = await provider.ResolveAsync(query, ct);
                if(providerResult != null)
                {
                    await _cache.StoreAsync(query, providerResult, ct);
                    return providerResult;
                }
            }

            return null;
        }
    }
}
