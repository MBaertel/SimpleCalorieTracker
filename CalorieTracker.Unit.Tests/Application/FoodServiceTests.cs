using AutoFixture;
using CalorieTracker.Application.Foods;
using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Repositories;
using CalorieTracker.Domain.Types;
using CalorieTracker.Infrastructure.FoodResolution;
using NSubstitute;
using NUnit.Framework;

namespace CalorieTracker.Unit.Tests.Application;

[TestFixture]
public class FoodServiceTests : UnitTestBase
{
    private IConsumableRepository _consumables = null!;
    private IFoodResolver         _resolver    = null!;
    private FoodService           _sut         = null!;

    [SetUp]
    public override void SetUp()
    {
        base.SetUp();
        _consumables = AutoSubstitute.Freeze<IConsumableRepository>();
        _resolver    = AutoSubstitute.Freeze<IFoodResolver>();
        _sut         = AutoSubstitute.Create<FoodService>();
    }

    // ── SearchAsync (barcode) ─────────────────────────────────────────────────

    [Test]
    public async Task SearchAsync_Barcode_LocalHit_ReturnsLocal_SkipsResolver()
    {
        var food = new Food(Guid.NewGuid(), "Apple", null,
                            new Nutrition(52, 0.3m, 14, 0.2m, 10, 0.001m, 2.4m), "123");
        _consumables.GetByBarcodeAsync("123", default).Returns(food);

        var result = await _sut.SearchAsync(new SearchFoodsQuery(Barcode: "123"));

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Consumable.Name, Is.EqualTo("Apple"));
        await _resolver.DidNotReceiveWithAnyArgs().ResolveAsync(default!, default);
    }

    [Test]
    public async Task SearchAsync_Barcode_LocalMiss_FallsBackToResolver()
    {
        _consumables.GetByBarcodeAsync("123", default).Returns((Consumable?)null);
        var externalFood = new Food(Guid.NewGuid(), "Banana", null,
                                    new Nutrition(89, 1.1m, 23, 0.3m, 12, 0.001m, 2.6m), "123");
        var resolution   = new FoodResolutionResult(externalFood, "test", DateTimeOffset.UtcNow);
        _resolver.ResolveAsync(Arg.Any<FoodQuery>(), default).Returns(resolution);

        var result = await _sut.SearchAsync(new SearchFoodsQuery(Barcode: "123"));

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].IsExternal, Is.True);
    }

    [Test]
    public async Task SearchAsync_Barcode_BothMiss_ReturnsEmpty()
    {
        _consumables.GetByBarcodeAsync(Arg.Any<string>(), default).Returns((Consumable?)null);
        _resolver.ResolveAsync(Arg.Any<FoodQuery>(), default).Returns((FoodResolutionResult?)null);

        var result = await _sut.SearchAsync(new SearchFoodsQuery(Barcode: "999"));

        Assert.That(result, Is.Empty);
    }

    // ── SearchAsync (name) ────────────────────────────────────────────────────

    [Test]
    public async Task SearchAsync_Name_ReturnsLocalResults()
    {
        var foods = new List<Consumable>
        {
            new Food(Guid.NewGuid(), "Apple Juice", null,
                     new Nutrition(46, 0.1m, 11, 0.1m, 10, 0.01m, 0.2m)),
        };
        _consumables.SearchAsync("apple", default).Returns(foods);

        var result = await _sut.SearchAsync(new SearchFoodsQuery(Name: "apple"));

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Consumable.Name, Is.EqualTo("Apple Juice"));
    }

    [Test]
    public async Task SearchAsync_EmptyQuery_ReturnsEmpty()
    {
        var result = await _sut.SearchAsync(new SearchFoodsQuery());

        Assert.That(result, Is.Empty);
        await _consumables.DidNotReceiveWithAnyArgs().SearchAsync(default!, default);
    }

    // ── GetByIdAsync ──────────────────────────────────────────────────────────

    [Test]
    public async Task GetByIdAsync_KnownId_ReturnsDto()
    {
        var id   = Guid.NewGuid();
        var food = new Food(id, "Rice", null,
                            new Nutrition(130, 2.7m, 28, 0.3m, 0.1m, 0.001m, 0.4m));
        _consumables.GetByIdAsync(id, default).Returns(food);

        var dto = await _sut.GetByIdAsync(id);

        Assert.That(dto, Is.Not.Null);
        Assert.That(dto!.Consumable.Id, Is.EqualTo(id));
        Assert.That(dto.Consumable.Name, Is.EqualTo("Rice"));
    }

    [Test]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        _consumables.GetByIdAsync(Arg.Any<Guid>(), default).Returns((Consumable?)null);

        var dto = await _sut.GetByIdAsync(Guid.NewGuid());

        Assert.That(dto, Is.Null);
    }

    // ── AddAsync ──────────────────────────────────────────────────────────────

    [Test]
    public async Task AddAsync_PersistsFood_ReturnsNewId()
    {
        var command = new AddFoodCommand("Oats", null,
                                         new Nutrition(389, 17, 66, 7, 1, 0.005m, 11));

        var id = await _sut.AddAsync(command);

        Assert.That(id, Is.Not.EqualTo(Guid.Empty));
        await _consumables.Received(1).AddAsync(
            Arg.Is<Consumable>(c => c.Name == "Oats" && c.Id == id), default);
    }
}