using Domain.Foods;

namespace ApplicationLibrary.Foods
{
    /// <summary>
    /// An online food database: Open Food Facts for packaged products, USDA FoodData Central for raw ingredients.
    /// Returned foods are not saved; use <see cref="IFoodLookupService.ImportAsync"/> to keep one.
    /// </summary>
    public interface IOnlineFoodDatabase
    {
        /// <summary>Display name of the source, e.g. "Open Food Facts".</summary>
        string Name { get; }

        /// <summary>The kind of food it knows.</summary>
        FoodKind Kind => FoodKind.Packaged;

        /// <summary>Null when the source doesn't know the barcode, or doesn't do barcodes.</summary>
        Task<Food?> GetByBarcode(string barcode, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Food>> Search(string query, int maxResults = 20, CancellationToken cancellationToken = default);

        /// <summary>Fills in what a search result leaves out (e.g. household measures) before the food is saved.</summary>
        Task<Food> CompleteAsync(Food food, CancellationToken cancellationToken = default) => Task.FromResult(food);
    }
}
