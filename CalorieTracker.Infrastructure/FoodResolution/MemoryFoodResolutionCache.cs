using CalorieTracker.Domain.Foods;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace CalorieTracker.Infrastructure.FoodResolution
{
    public class MemoryFoodResolutionCache : IFoodResolutionCache
    {
        private readonly Dictionary<string,FoodResolutionResult> _store = new();
        private readonly Dictionary<DateTimeOffset, string> _keysByTime = new();
        private static readonly int maxEntries = 50;

        public Task<FoodResolutionResult?> GetAsync(FoodQuery query, CancellationToken ct)
        {
            var key = BuildKey(query);
            if (_store.ContainsKey(key))
                return Task.FromResult<FoodResolutionResult?>(_store[key]);
            else
                return Task.FromResult<FoodResolutionResult?>(null);
        }

        public Task StoreAsync(FoodQuery query, FoodResolutionResult result, CancellationToken ct)
        {
            var key = BuildKey(query);
            if(_store.Count + 1 > maxEntries)
            {
                var oldest = _keysByTime.OrderBy(kvp => kvp.Key)
                    .First();
                _store.Remove(oldest.Value);
                _keysByTime.Remove(oldest.Key);
            }

            _store.Add(key, result);
            _keysByTime.Add(DateTimeOffset.UtcNow, key);

            return Task.CompletedTask;
        }

        private string BuildKey(FoodQuery query) =>
            $"{query.Name ?? string.Empty}:{query.Barcode ?? string.Empty}";
    }
}
