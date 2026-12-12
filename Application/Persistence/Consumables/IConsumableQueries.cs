namespace ApplicationLibrary.Persistence.Consumables
{
    /// <summary>
    /// Read side: lightweight lookups that return read models instead of full domain objects.
    /// Load a full <see cref="Domain.Foods.Consumable"/> via <see cref="IConsumableRepository.Get"/> when needed.
    /// </summary>
    public interface IConsumableQueries
    {
        /// <param name="includeCatalog">Also the built-in ingredient catalog (thousands of foods); off for "my foods" lists.</param>
        Task<IReadOnlyList<ConsumableSummary>> Search(string name, StringComparisonType comparison = StringComparisonType.StartsWith,
            bool includeCatalog = true);

        /// <summary>The food with this barcode, if one is saved.</summary>
        Task<ConsumableSummary?> FindByBarcode(string barcode);

        /// <summary>The food imported from this online source entry (e.g. "usda:173904"), if one is saved.</summary>
        Task<ConsumableSummary?> FindBySourceId(string sourceId);
    }
}
