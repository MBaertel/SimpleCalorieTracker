using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Repositories;

namespace CalorieTracker.Infrastructure.Services.Repositories.Mocking;

public class MockConsumableRepository : IConsumableRepository
{
    private readonly Dictionary<Guid, Consumable> _store = new();

    public Task<Consumable?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_store.GetValueOrDefault(id));

    public Task<Consumable?> GetByBarcodeAsync(string barcode, CancellationToken ct = default) =>
        Task.FromResult(_store.Values
            .OfType<Food>()
            .FirstOrDefault(f => f.Barcode == barcode) as Consumable);

    public Task<IReadOnlyList<Consumable>> SearchAsync(string query, CancellationToken ct = default)
    {
        IReadOnlyList<Consumable> result = _store.Values
            .Where(x => x.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return Task.FromResult(result);
    }

    public Task AddAsync(Consumable consumable, CancellationToken ct = default)
    {
        _store[consumable.Id] = consumable;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Consumable consumable, CancellationToken ct = default)
    {
        _store[consumable.Id] = consumable;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        _store.Remove(id);
        return Task.CompletedTask;
    }
}
