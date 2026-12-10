using Domain.Foods;

namespace ApplicationLibrary.Persistence.Consumables
{
    /// <summary>
    /// Write side: loads and saves complete <see cref="Consumable"/> domain objects.
    /// For lists and searches use <see cref="IConsumableQueries"/>.
    /// </summary>
    public interface IConsumableRepository
    {
        Task<Consumable?> Get(Guid id);
        Task<Guid?> Add(Consumable consumable);
        Task<bool> Update(Consumable consumable);
        Task<bool> Delete(Guid id);
    }
}
