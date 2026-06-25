namespace CalorieTracker.Infrastructure.FoodResolution;

public class MemoryFoodResolutionCache : IFoodResolutionCache
{
    private const int MaxEntries = 50;

    private readonly Dictionary<string, IEnumerable<FoodResolutionResult>> _store = new();
    private readonly Dictionary<DateTimeOffset, string> _keysByTime = new();

    public Task<IEnumerable<FoodResolutionResult>?> GetAsync(FoodQuery query, CancellationToken ct)
    {
        _store.TryGetValue(BuildKey(query), out var result);
        return Task.FromResult<IEnumerable<FoodResolutionResult>?>(result);
    }

    public Task StoreAsync(FoodQuery query, IEnumerable<FoodResolutionResult> result, CancellationToken ct)
    {
        var key = BuildKey(query);

        if (_store.Count >= MaxEntries)
        {
            var oldest = _keysByTime.OrderBy(kvp => kvp.Key).First();
            _store.Remove(oldest.Value);
            _keysByTime.Remove(oldest.Key);
        }

        _store[key] = result;
        _keysByTime[DateTimeOffset.UtcNow] = key;

        return Task.CompletedTask;
    }

    private static string BuildKey(FoodQuery query) =>
        $"{query.Name ?? string.Empty}:{query.Barcode ?? string.Empty}";
}
