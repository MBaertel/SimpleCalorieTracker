using ApplicationLibrary.Persistence.Consumables;
using Domain.Foods;

namespace ApplicationLibrary.Foods
{
    public interface IFoodLookupService
    {
        /// <summary>Name of the source for packaged products (barcodes), for labels.</summary>
        string OnlineSourceName { get; }

        /// <summary>Name of the source for this kind of food, or null if there is none.</summary>
        string? SourceName(FoodKind kind);

        /// <summary>
        /// The food with this barcode: a saved one if it exists, otherwise one seen before (kept on the device),
        /// otherwise it is looked up online. Only saved foods are in "My foods"; save the others with
        /// <see cref="ImportAsync"/> once they are used. Null if none knows it.
        /// </summary>
        Task<Food?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Online results for this kind of food that were seen before and are kept on the device, found without going online.
        /// Results are not saved.
        /// </summary>
        Task<IReadOnlyList<Food>> SearchRecentAsync(string query, FoodKind kind = FoodKind.Packaged, CancellationToken cancellationToken = default);

        /// <summary>
        /// Searches the online source for this kind of food. Results are not saved, but packaged products are kept
        /// on the device so they are found first next time (see <see cref="SearchRecentAsync"/>).
        /// </summary>
        Task<IReadOnlyList<Food>> SearchOnlineAsync(string query, FoodKind kind = FoodKind.Packaged, CancellationToken cancellationToken = default);

        /// <summary>
        /// Saves an online result locally (with the details a search leaves out), or returns the saved food
        /// with the same id, barcode or source. Safe to call with a food that is already saved.
        /// </summary>
        Task<Food> ImportAsync(Food food);
    }

    public class FoodLookupService : IFoodLookupService
    {
        private const int MinimumQueryLength = 3;
        /// <summary>At most this many kept results per search.</summary>
        public const int MaxRecentResults = 20;
        /// <summary>Only packaged products (Open Food Facts) are kept; raw ingredients have the built-in catalog.</summary>
        private static bool IsCached(FoodKind kind) => kind == FoodKind.Packaged;

        private readonly IConsumableRepository _repository;
        private readonly IConsumableQueries _queries;
        private readonly IReadOnlyList<IOnlineFoodDatabase> _sources;
        private readonly IOnlineFoodCache _cache;

        public FoodLookupService(IConsumableRepository repository, IConsumableQueries queries, IEnumerable<IOnlineFoodDatabase> sources,
            IOnlineFoodCache cache)
        {
            _repository = repository;
            _queries = queries;
            _sources = sources.ToList();
            _cache = cache;
        }

        private IOnlineFoodDatabase? Source(FoodKind kind) => _sources.FirstOrDefault(x => x.Kind == kind);

        public string OnlineSourceName => SourceName(FoodKind.Packaged) ?? "the online database";

        public string? SourceName(FoodKind kind) => Source(kind)?.Name;

        public async Task<Food?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
        {
            barcode = NormalizeBarcode(barcode);
            if (barcode.Length == 0) return null;

            if (await FindSavedAsync(await _queries.FindByBarcode(barcode)) is { } saved) return saved;

            var found = await _cache.FindByBarcodeAsync(barcode, cancellationToken);
            if (found == null)
            {
                if (Source(FoodKind.Packaged) is not { } source) return null;
                found = await source.GetByBarcode(barcode, cancellationToken);
                if (found == null) return null;
            }
            // Kept (again), so it is found offline and stays among the most recent.
            await _cache.StoreAsync(new[] { found }, cancellationToken);
            return found;
        }

        public async Task<IReadOnlyList<Food>> SearchRecentAsync(string query, FoodKind kind = FoodKind.Packaged, CancellationToken cancellationToken = default)
        {
            query = query.Trim();
            if (query.Length == 0 || !IsCached(kind)) return Array.Empty<Food>();
            return await _cache.SearchAsync(query, kind, MaxRecentResults, cancellationToken);
        }

        public async Task<IReadOnlyList<Food>> SearchOnlineAsync(string query, FoodKind kind = FoodKind.Packaged, CancellationToken cancellationToken = default)
        {
            query = query.Trim();
            if (query.Length < MinimumQueryLength || Source(kind) is not { } source) return Array.Empty<Food>();
            var results = await source.Search(query, cancellationToken: cancellationToken);
            if (IsCached(kind) && results.Count > 0) await _cache.StoreAsync(results, cancellationToken);
            return results;
        }

        public async Task<Food> ImportAsync(Food food)
        {
            if (await FindSameAsync(food.Id) is { } same) return same;
            if (food.Barcode != null && await FindSavedAsync(await _queries.FindByBarcode(food.Barcode)) is { } byBarcode)
                return byBarcode;
            if (food.SourceId != null && await FindSavedAsync(await _queries.FindBySourceId(food.SourceId)) is { } bySource)
                return bySource;

            if (Source(food.Kind) is { } source) food = await source.CompleteAsync(food);

            if (await _repository.Add(food) == null)
                throw new InvalidOperationException($"“{food.Name}” could not be saved.");
            return food;
        }

        /// <summary>The food if it is already saved. A failed read counts as not saved: adding it then reports the problem.</summary>
        private async Task<Food?> FindSameAsync(Guid id)
        {
            try
            {
                return await _repository.Get(id) as Food;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return null;
            }
        }

        private async Task<Food?> FindSavedAsync(ConsumableSummary? summary) =>
            summary == null ? null : await _repository.Get(summary.Id) as Food;

        private static string NormalizeBarcode(string barcode) =>
            new string((barcode ?? string.Empty).Where(char.IsDigit).ToArray());
    }
}
