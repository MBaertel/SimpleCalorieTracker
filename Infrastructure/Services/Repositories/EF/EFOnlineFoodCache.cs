using ApplicationLibrary.Foods;
using Domain.Foods;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace Infrastructure.Services.Repositories.EF
{
    /// <summary>
    /// <see cref="IOnlineFoodCache"/> in the app's database (table OnlineFoodCache). Each call uses its own short-lived context,
    /// so the cache can be written while a search runs on the shared one; calls are also taken one at a time.
    /// </summary>
    public sealed class EFOnlineFoodCache : IOnlineFoodCache
    {
        public const int DefaultCapacity = 2000;

        private readonly Func<CalorieDbContext> _createContext;
        private readonly SemaphoreSlim _gate = new(1, 1);

        /// <param name="createContext">A new context per call; it is disposed after the call.</param>
        public EFOnlineFoodCache(Func<CalorieDbContext> createContext, int capacity = DefaultCapacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
            _createContext = createContext;
            Capacity = capacity;
        }

        public int Capacity { get; }

        public async Task StoreAsync(IReadOnlyList<Food> foods, CancellationToken cancellationToken = default)
        {
            // The first result is the best match: it gets the highest "seen" mark of the batch.
            var keyed = foods
                .Select(x => (Key: CachedOnlineFoodEntity.KeyFor(x), Food: x))
                .Where(x => x.Key != null)
                .DistinctBy(x => x.Key)
                .ToList();
            if (keyed.Count == 0) return;

            await _gate.WaitAsync(cancellationToken);
            try
            {
                await using var db = _createContext();
                var keys = keyed.Select(x => x.Key!).ToList();
                var existing = await db.OnlineFoodCache.Where(x => keys.Contains(x.Key)).ToDictionaryAsync(x => x.Key, cancellationToken);
                var next = (await db.OnlineFoodCache.MaxAsync(x => (long?)x.LastSeen, cancellationToken) ?? 0) + keyed.Count;

                foreach (var (key, food) in keyed)
                {
                    if (!existing.TryGetValue(key!, out var row))
                    {
                        row = new CachedOnlineFoodEntity { Key = key! };
                        db.OnlineFoodCache.Add(row);
                    }
                    row.CopyFrom(food);
                    row.LastSeen = next--;
                }
                await db.SaveChangesAsync(cancellationToken);

                // Make room: the foods seen longest ago go first.
                var excess = await db.OnlineFoodCache.CountAsync(cancellationToken) - Capacity;
                if (excess > 0)
                {
                    var oldest = db.OnlineFoodCache.OrderBy(x => x.LastSeen).Take(excess).Select(x => x.Key);
                    await db.OnlineFoodCache.Where(x => oldest.Contains(x.Key)).ExecuteDeleteAsync(cancellationToken);
                }
            }
            catch (DbUpdateException ex)
            {
                // The cache is a convenience: a failed write must not fail the search or scan that triggered it.
                Debug.WriteLine($"Keeping online results failed: {ex}");
            }
            finally
            {
                _gate.Release();
            }
        }

        public async Task<IReadOnlyList<Food>> SearchAsync(string query, FoodKind kind, int maxResults, CancellationToken cancellationToken = default)
        {
            var text = query.Trim().ToLowerInvariant();
            if (text.Length == 0 || maxResults <= 0) return Array.Empty<Food>();

            await _gate.WaitAsync(cancellationToken);
            try
            {
                await using var db = _createContext();
                // Names starting with the query first, then the most recently seen.
                var rows = await db.OnlineFoodCache.AsNoTracking()
                    .Where(x => x.FoodKind == kind && x.SearchText.Contains(text))
                    .OrderBy(x => x.SearchText.StartsWith(text) ? 0 : 1)
                    .ThenByDescending(x => x.LastSeen)
                    .Take(maxResults)
                    .ToListAsync(cancellationToken);
                return rows.Select(x => x.ToDomain()).OfType<Food>().ToList();
            }
            finally
            {
                _gate.Release();
            }
        }

        public async Task<Food?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(barcode)) return null;
            var key = $"barcode:{barcode.Trim()}";

            await _gate.WaitAsync(cancellationToken);
            try
            {
                await using var db = _createContext();
                var row = await db.OnlineFoodCache.AsNoTracking().FirstOrDefaultAsync(x => x.Key == key, cancellationToken);
                return row?.ToDomain();
            }
            finally
            {
                _gate.Release();
            }
        }

        public async Task<int> CountAsync(CancellationToken cancellationToken = default)
        {
            await _gate.WaitAsync(cancellationToken);
            try
            {
                await using var db = _createContext();
                return await db.OnlineFoodCache.CountAsync(cancellationToken);
            }
            finally
            {
                _gate.Release();
            }
        }
    }
}
