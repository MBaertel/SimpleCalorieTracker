namespace ApplicationLibrary.Persistence.Consumables
{
    /// <summary>
    /// Read side: lightweight lookups that return read models instead of full domain objects.
    /// Load a full <see cref="Domain.Foods.Consumable"/> via <see cref="IConsumableRepository.Get"/> when needed.
    /// </summary>
    public interface IConsumableQueries
    {
        Task<IReadOnlyList<ConsumableSummary>> Search(string name, StringComparisonType comparison = StringComparisonType.StartsWith);

        /// <summary>The food with this barcode, if one is saved.</summary>
        Task<ConsumableSummary?> FindByBarcode(string barcode);
    }
}
