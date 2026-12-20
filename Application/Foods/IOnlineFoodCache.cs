using Domain.Foods;

namespace ApplicationLibrary.Foods
{
    /// <summary>
    /// Online results seen before (search results and scanned products), kept on the device so they are found
    /// first, and offline. Not the user's foods: a cached food is saved with <see cref="IFoodLookupService.ImportAsync"/>
    /// once it is used. Holds at most <see cref="Capacity"/> foods; the ones seen longest ago make room.
    /// </summary>
    public interface IOnlineFoodCache
    {
        int Capacity { get; }

        /// <summary>Adds the foods, or refreshes them (data and recency) if already kept. Foods without a barcode or source id are skipped.</summary>
        Task StoreAsync(IReadOnlyList<Food> foods, CancellationToken cancellationToken = default);

        /// <summary>Kept foods of this kind whose name or description contains <paramref name="query"/>, best matches first.</summary>
        Task<IReadOnlyList<Food>> SearchAsync(string query, FoodKind kind, int maxResults, CancellationToken cancellationToken = default);

        /// <summary>The kept food with this barcode, if any.</summary>
        Task<Food?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);

        Task<int> CountAsync(CancellationToken cancellationToken = default);
    }

    /// <summary>Keeps nothing; for tools and tests that don't need a cache.</summary>
    public sealed class NoOnlineFoodCache : IOnlineFoodCache
    {
        public int Capacity => 0;
        public Task StoreAsync(IReadOnlyList<Food> foods, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<Food>> SearchAsync(string query, FoodKind kind, int maxResults, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Food>>(Array.Empty<Food>());
        public Task<Food?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default) => Task.FromResult<Food?>(null);
        public Task<int> CountAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
    }
}
