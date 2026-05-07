using CalorieTracker.Domain.Types;
using CalorieTracker.Infrastructure.FoodResolution;
using CalorieTracker.Infrastructure.Persistence.Entities;
using NUnit.Framework;

namespace CalorieTracker.Integration.Tests.FoodResolution;

[TestFixture]
public class FoodResolutionCacheTests : IntegrationTestBase
{
    private FoodResolutionCache _sut = null!;

    [SetUp]
    public override async Task SetUpAsync()
    {
        await base.SetUpAsync();
        _sut = new FoodResolutionCache(Db);
    }

    private static FoodResolutionResult MakeResult(string name = "Apple") =>
        new(name, new Nutrition(52, 0.3m, 14, 0.2m, 10, 0.001m, 2.4m),
            Barcode: null, SourceProvider: "test", ResolvedAt: DateTimeOffset.UtcNow);

    // ── StoreAsync / GetAsync ────────────────────────────────────────────────

    [Test]
    public async Task StoreAsync_ThenGetAsync_ByBarcode_ReturnsCachedResult()
    {
        var query  = new FoodQuery(Barcode: "0123456789");
        var result = MakeResult("Granola Bar");

        await _sut.StoreAsync(query, result, default);

        var cached = await _sut.GetAsync(query, default);
        Assert.That(cached, Is.Not.Null);
        Assert.That(cached!.Name, Is.EqualTo("Granola Bar"));
    }

    [Test]
    public async Task StoreAsync_ThenGetAsync_ByName_ReturnsCachedResult()
    {
        var query  = new FoodQuery(Name: "oatmeal");
        var result = MakeResult("Oatmeal");

        await _sut.StoreAsync(query, result, default);

        var cached = await _sut.GetAsync(query, default);
        Assert.That(cached, Is.Not.Null);
        Assert.That(cached!.Name, Is.EqualTo("Oatmeal"));
    }

    [Test]
    public async Task GetAsync_Miss_ReturnsNull()
    {
        var cached = await _sut.GetAsync(new FoodQuery(Barcode: "9999"), default);
        Assert.That(cached, Is.Null);
    }

    [Test]
    public async Task StoreAsync_ExistingKey_UpdatesEntry()
    {
        var query = new FoodQuery(Name: "chicken");

        await _sut.StoreAsync(query, MakeResult("Chicken Breast"), default);
        await _sut.StoreAsync(query, MakeResult("Chicken Thigh"), default);

        var cached = await _sut.GetAsync(query, default);
        Assert.That(cached!.Name, Is.EqualTo("Chicken Thigh"));

        // exactly one row
        Assert.That(Db.ResolvedFoods.Count(), Is.EqualTo(1));
    }

    // ── TTL / expiry ──────────────────────────────────────────────────────────

    [Test]
    public async Task GetAsync_ExpiredEntry_ReturnsNull_AndDeletesRow()
    {
        var key = "barcode:expired";
        Db.ResolvedFoods.Add(new ResolvedFoodEntity
        {
            Id         = Guid.NewGuid(),
            QueryKey   = key,
            ResultJson = System.Text.Json.JsonSerializer.Serialize(MakeResult("Old Food")),
            ResolvedAt = DateTimeOffset.UtcNow.AddDays(-31),
            ExpiresAt  = DateTimeOffset.UtcNow.AddDays(-1),
        });
        await Db.SaveChangesAsync();

        var cached = await _sut.GetAsync(new FoodQuery(Barcode: "expired"), default);

        Assert.That(cached, Is.Null);
        Assert.That(Db.ResolvedFoods.Count(), Is.EqualTo(0));
    }

    [Test]
    public async Task GetAsync_NotExpired_ReturnsResult()
    {
        var key    = "name:fresh";
        var result = MakeResult("Fresh Food");
        Db.ResolvedFoods.Add(new ResolvedFoodEntity
        {
            Id         = Guid.NewGuid(),
            QueryKey   = key,
            ResultJson = System.Text.Json.JsonSerializer.Serialize(result),
            ResolvedAt = DateTimeOffset.UtcNow,
            ExpiresAt  = DateTimeOffset.UtcNow.AddDays(29),
        });
        await Db.SaveChangesAsync();

        var cached = await _sut.GetAsync(new FoodQuery(Name: "fresh"), default);

        Assert.That(cached, Is.Not.Null);
        Assert.That(cached!.Name, Is.EqualTo("Fresh Food"));
    }

    // ── Case normalisation ────────────────────────────────────────────────────

    [Test]
    public async Task GetAsync_NameLookup_IsCaseInsensitive()
    {
        var query  = new FoodQuery(Name: "Salmon");
        await _sut.StoreAsync(query, MakeResult("Salmon"), default);

        // Lookup with different case
        var cached = await _sut.GetAsync(new FoodQuery(Name: "SALMON"), default);

        Assert.That(cached, Is.Not.Null);
    }
}