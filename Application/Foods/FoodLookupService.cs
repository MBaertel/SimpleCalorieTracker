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
        /// The food with this barcode: a saved one if it exists, otherwise it is looked up online and saved.
        /// Null if neither knows it.
        /// </summary>
        Task<Food?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);

        /// <summary>Searches the online source for this kind of food. Results are not saved.</summary>
        Task<IReadOnlyList<Food>> SearchOnlineAsync(string query, FoodKind kind = FoodKind.Packaged, CancellationToken cancellationToken = default);

        /// <summary>
        /// Saves an online result locally (with the details a search leaves out), or returns the saved food
        /// with the same barcode or source.
        /// </summary>
        Task<Food> ImportAsync(Food food);
    }

    public class FoodLookupService : IFoodLookupService
    {
        private const int MinimumQueryLength = 3;

        private readonly IConsumableRepository _repository;
        private readonly IConsumableQueries _queries;
        private readonly IReadOnlyList<IOnlineFoodDatabase> _sources;

        public FoodLookupService(IConsumableRepository repository, IConsumableQueries queries, IEnumerable<IOnlineFoodDatabase> sources)
        {
            _repository = repository;
            _queries = queries;
            _sources = sources.ToList();
        }

        private IOnlineFoodDatabase? Source(FoodKind kind) => _sources.FirstOrDefault(x => x.Kind == kind);

        public string OnlineSourceName => SourceName(FoodKind.Packaged) ?? "the online database";

        public string? SourceName(FoodKind kind) => Source(kind)?.Name;

        public async Task<Food?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
        {
            barcode = NormalizeBarcode(barcode);
            if (barcode.Length == 0) return null;

            if (await FindSavedAsync(await _queries.FindByBarcode(barcode)) is { } saved) return saved;

            if (Source(FoodKind.Packaged) is not { } source) return null;
            var online = await source.GetByBarcode(barcode, cancellationToken);
            return online == null ? null : await ImportAsync(online);
        }

        public async Task<IReadOnlyList<Food>> SearchOnlineAsync(string query, FoodKind kind = FoodKind.Packaged, CancellationToken cancellationToken = default)
        {
            query = query.Trim();
            if (query.Length < MinimumQueryLength || Source(kind) is not { } source) return Array.Empty<Food>();
            return await source.Search(query, cancellationToken: cancellationToken);
        }

        public async Task<Food> ImportAsync(Food food)
        {
            if (food.Barcode != null && await FindSavedAsync(await _queries.FindByBarcode(food.Barcode)) is { } byBarcode)
                return byBarcode;
            if (food.SourceId != null && await FindSavedAsync(await _queries.FindBySourceId(food.SourceId)) is { } bySource)
                return bySource;

            if (Source(food.Kind) is { } source) food = await source.CompleteAsync(food);

            if (await _repository.Add(food) == null)
                throw new InvalidOperationException($"“{food.Name}” could not be saved.");
            return food;
        }

        private async Task<Food?> FindSavedAsync(ConsumableSummary? summary) =>
            summary == null ? null : await _repository.Get(summary.Id) as Food;

        private static string NormalizeBarcode(string barcode) =>
            new string((barcode ?? string.Empty).Where(char.IsDigit).ToArray());
    }
}
