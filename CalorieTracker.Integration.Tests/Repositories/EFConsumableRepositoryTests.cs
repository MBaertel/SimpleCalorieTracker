using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Types;
using CalorieTracker.Infrastructure.Services.Repositories.EF;
using NUnit.Framework;

namespace CalorieTracker.Integration.Tests.Repositories;

[TestFixture]
public class EFConsumableRepositoryTests : IntegrationTestBase
{
    private EFConsumableRepository _sut = null!;

    [SetUp]
    public override async Task SetUpAsync()
    {
        await base.SetUpAsync();
        _sut = new EFConsumableRepository(Db);
    }

    private static Food MakeFood(string name = "Apple", string? barcode = null) =>
        new(Guid.NewGuid(), name, null, string.Empty,
            new Nutrition(52, 0.3m, 14, 0.2m, 10, 0.001m, 2.4m), barcode);

    [Test]
    public async Task AddAsync_ThenGetById_ReturnsSameFood()
    {
        var food = MakeFood("Banana");
        await _sut.AddAsync(food);

        var result = await _sut.GetByIdAsync(food.Id);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Name, Is.EqualTo("Banana"));
        Assert.That(result.Id, Is.EqualTo(food.Id));
    }

    [Test]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        var result = await _sut.GetByIdAsync(Guid.NewGuid());
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetByBarcodeAsync_ExistingBarcode_ReturnsFood()
    {
        var food = MakeFood("Rice Cakes", "7891234567890");
        await _sut.AddAsync(food);

        var result = await _sut.GetByBarcodeAsync("7891234567890");

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Name, Is.EqualTo("Rice Cakes"));
    }

    [Test]
    public async Task GetByBarcodeAsync_UnknownBarcode_ReturnsNull()
    {
        var result = await _sut.GetByBarcodeAsync("0000000000000");
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task SearchAsync_PartialName_ReturnsMatchingFoods()
    {
        await _sut.AddAsync(MakeFood("Apple Juice"));
        await _sut.AddAsync(MakeFood("Green Apple"));
        await _sut.AddAsync(MakeFood("Banana"));

        var results = await _sut.SearchAsync("apple");

        Assert.That(results, Has.Count.EqualTo(2));
        Assert.That(results.Select(r => r.Name),
            Is.EquivalentTo(new[] { "Apple Juice", "Green Apple" }));
    }

    [Test]
    public async Task SearchAsync_NoMatch_ReturnsEmpty()
    {
        await _sut.AddAsync(MakeFood("Oats"));

        var results = await _sut.SearchAsync("xyz");

        Assert.That(results, Is.Empty);
    }

    [Test]
    public async Task UpdateAsync_ChangesDescription_PersistedToDb()
    {
        var food = MakeFood("Mango");
        await _sut.AddAsync(food);

        var fetched = (Food)(await _sut.GetByIdAsync(food.Id))!;
        fetched.Description = "Sweet tropical fruit";
        await _sut.UpdateAsync(fetched);

        var updated = await _sut.GetByIdAsync(food.Id);
        Assert.That(updated!.Description, Is.EqualTo("Sweet tropical fruit"));
    }

    [Test]
    public async Task DeleteAsync_RemovesFood_GetByIdReturnsNull()
    {
        var food = MakeFood("Pear");
        await _sut.AddAsync(food);

        await _sut.DeleteAsync(food.Id);

        var result = await _sut.GetByIdAsync(food.Id);
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task AddAsync_NutritionPersistedAndRestoredCorrectly()
    {
        var nutrition = new Nutrition(200m, 10m, 30m, 5m, 8m, 0.5m, 3m);
        var food      = new Food(Guid.NewGuid(), "Granola Bar", null, string.Empty, nutrition);
        await _sut.AddAsync(food);

        var result = (Food)(await _sut.GetByIdAsync(food.Id))!;

        var n = result.NutritionPer100g;
        Assert.That(n.Calories, Is.EqualTo(200m));
        Assert.That(n.Protein,  Is.EqualTo(10m));
        Assert.That(n.Carbs,    Is.EqualTo(30m));
        Assert.That(n.Fat,      Is.EqualTo(5m));
    }
}