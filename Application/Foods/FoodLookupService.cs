using ApplicationLibrary.Persistence.Consumables;
using Domain.Foods;

namespace ApplicationLibrary.Foods
{
    public interface IFoodLookupService
    {
        /// <summary>Name of the online source, for labels.</summary>
        string OnlineSourceName { get; }

        /// <summary>
        /// The food with this barcode: a saved one if it exists, otherwise it is looked up online and saved.
        /// Null if neither knows it.
        /// </summary>
        Task<Food?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);

        /// <summary>Searches the online database. Results are not saved.</summary>
        Task<IReadOnlyList<Food>> SearchOnlineAsync(string query, CancellationToken cancellationToken = default);

        /// <summary>Saves an online result locally, or returns the saved food with the same barcode.</summary>
        Task<Food> ImportAsync(Food food);
    }

    public class FoodLookupService : IFoodLookupService
    {
        private const int MinimumQueryLength = 3;

        private readonly IConsumableRepository _repository;
        private readonly IConsumableQueries _queries;
        private readonly IOnlineFoodDatabase _online;

        public FoodLookupService(IConsumableRepository repository, IConsumableQueries queries, IOnlineFoodDatabase online)
        {
            _repository = repository;
            _queries = queries;
            _online = online;
        }

        public string OnlineSourceName => _online.Name;

        public async Task<Food?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
        {
            barcode = NormalizeBarcode(barcode);
            if (barcode.Length == 0) return null;

            if (await FindSavedAsync(barcode) is { } saved) return saved;

            var online = await _online.GetByBarcode(barcode, cancellationToken);
            return online == null ? null : await ImportAsync(online);
        }

        public async Task<IReadOnlyList<Food>> SearchOnlineAsync(string query, CancellationToken cancellationToken = default)
        {
            query = query.Trim();
            if (query.Length < MinimumQueryLength) return Array.Empty<Food>();
            return await _online.Search(query, cancellationToken: cancellationToken);
        }

        public async Task<Food> ImportAsync(Food food)
        {
            if (food.Barcode != null && await FindSavedAsync(food.Barcode) is { } existing)
                return existing;

            if (await _repository.Add(food) == null)
                throw new InvalidOperationException($"“{food.Name}” could not be saved.");
            return food;
        }

        private async Task<Food?> FindSavedAsync(string barcode)
        {
            var summary = await _queries.FindByBarcode(barcode);
            return summary == null ? null : await _repository.Get(summary.Id) as Food;
        }

        private static string NormalizeBarcode(string barcode) =>
            new string((barcode ?? string.Empty).Where(char.IsDigit).ToArray());
    }
}
