using Domain.Foods;

namespace ApplicationLibrary.Foods
{
    /// <summary>
    /// An online product database (e.g. Open Food Facts). Returned foods are not saved;
    /// use <see cref="IFoodLookupService.ImportAsync"/> to keep one.
    /// </summary>
    public interface IOnlineFoodDatabase
    {
        /// <summary>Display name of the source, e.g. "Open Food Facts".</summary>
        string Name { get; }

        Task<Food?> GetByBarcode(string barcode, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Food>> Search(string query, int maxResults = 20, CancellationToken cancellationToken = default);
    }
}
