using CalorieTracker.Domain.Foods;

namespace CalorieTracker.Domain.Repositories;

public interface IConsumableRepository
{
    Task<Consumable?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Consumable?> GetByBarcodeAsync(string barcode, CancellationToken ct = default);
    Task<IReadOnlyList<Consumable>> SearchAsync(string query, CancellationToken ct = default);
    Task AddAsync(Consumable consumable, CancellationToken ct = default);
    Task UpdateAsync(Consumable consumable, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
