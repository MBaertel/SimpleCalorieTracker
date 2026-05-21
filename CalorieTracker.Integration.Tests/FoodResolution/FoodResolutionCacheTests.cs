using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Types;
using CalorieTracker.Infrastructure.FoodResolution;
using NUnit.Framework;

namespace CalorieTracker.Integration.Tests.FoodResolution;

[TestFixture]
public class FoodResolutionCacheTests
{
    private MemoryFoodResolutionCache _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _sut = new MemoryFoodResolutionCache();
    }

    private static FoodResolutionResult MakeResult(string name = "Apple") =>
        new(new Food(Guid.NewGuid(), name, null,
                new Nutrition(52, 0.3m, 14, 0.2m, 10, 0.001m, 2.4m)),
            "test", DateTimeOffset.UtcNow);

    [Test]
    public async Task StoreAsync_ThenGetAsync_ByBarcode_ReturnsCachedResult()
    {
        var query  = new FoodQuery(Barcode: "0123456789");
        var result = MakeResult("Granola Bar");

        await _sut.StoreAsync(query, result, default);

        var cached = await _sut.GetAsync(query, default);
        Assert.That(cached, Is.Not.Null);
        Assert.That(cached!.Consumable.Name, Is.EqualTo("Granola Bar"));
    }

    [Test]
    public async Task StoreAsync_ThenGetAsync_ByName_ReturnsCachedResult()
    {
        var query  = new FoodQuery(Name: "oatmeal");
        var result = MakeResult("Oatmeal");

        await _sut.StoreAsync(query, result, default);

        var cached = await _sut.GetAsync(query, default);
        Assert.That(cached, Is.Not.Null);
        Assert.That(cached!.Consumable.Name, Is.EqualTo("Oatmeal"));
    }

    [Test]
    public async Task GetAsync_Miss_ReturnsNull()
    {
        var cached = await _sut.GetAsync(new FoodQuery(Barcode: "9999"), default);
        Assert.That(cached, Is.Null);
    }
}