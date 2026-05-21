using AutoFixture;
using CalorieTracker.Domain.Foods;
using CalorieTracker.Domain.Types;
using CalorieTracker.Infrastructure.FoodResolution;
using NSubstitute;
using NUnit.Framework;

namespace CalorieTracker.Unit.Tests.Infrastructure;

[TestFixture]
public class CentralFoodResolverTests : UnitTestBase
{
    private IFoodResolutionCache _cache = null!;
    private IFoodProvider        _provA = null!;
    private IFoodProvider        _provB = null!;
    private CentralFoodResolver  _sut  = null!;

    private static readonly FoodResolutionResult SomeResult = new(
        new Food(Guid.NewGuid(), "Test Food", null,
            new Nutrition(100, 5, 20, 2, 5, 0.1m, 1), barcode: "111"),
        "test", DateTimeOffset.UtcNow);

    [SetUp]
    public override void SetUp()
    {
        base.SetUp();
        _cache = AutoSubstitute.Freeze<IFoodResolutionCache>();
        _provA = Substitute.For<IFoodProvider>();
        _provA.Name.Returns("ProviderA");
        _provB = Substitute.For<IFoodProvider>();
        _provB.Name.Returns("ProviderB");

        _sut = new CentralFoodResolver([_provA, _provB], _cache);
    }

    [Test]
    public async Task ResolveAsync_CacheHit_ReturnsCached_SkipsProviders()
    {
        var query = new FoodQuery(Barcode: "111");
        _cache.GetAsync(query, default).Returns(SomeResult);

        var result = await _sut.ResolveAsync(query, default);

        Assert.That(result, Is.EqualTo(SomeResult));
        await _provA.DidNotReceiveWithAnyArgs().ResolveAsync(default!, default);
        await _provB.DidNotReceiveWithAnyArgs().ResolveAsync(default!, default);
    }

    [Test]
    public async Task ResolveAsync_CacheMiss_FirstProviderHits_ReturnsAndStores()
    {
        var query = new FoodQuery(Barcode: "111");
        _cache.GetAsync(query, default).Returns((FoodResolutionResult?)null);
        _provA.ResolveAsync(query, default).Returns(SomeResult);

        var result = await _sut.ResolveAsync(query, default);

        Assert.That(result, Is.EqualTo(SomeResult));
        await _cache.Received(1).StoreAsync(query, SomeResult, default);
        await _provB.DidNotReceiveWithAnyArgs().ResolveAsync(default!, default);
    }

    [Test]
    public async Task ResolveAsync_FirstProviderMisses_FallsToSecond()
    {
        var query = new FoodQuery(Barcode: "222");
        _cache.GetAsync(query, default).Returns((FoodResolutionResult?)null);
        _provA.ResolveAsync(query, default).Returns((FoodResolutionResult?)null);
        _provB.ResolveAsync(query, default).Returns(SomeResult);

        var result = await _sut.ResolveAsync(query, default);

        Assert.That(result, Is.EqualTo(SomeResult));
        await _cache.Received(1).StoreAsync(query, SomeResult, default);
    }

    [Test]
    public async Task ResolveAsync_AllProvidersMiss_ReturnsNull_DoesNotStore()
    {
        var query = new FoodQuery(Name: "unknown");
        _cache.GetAsync(query, default).Returns((FoodResolutionResult?)null);
        _provA.ResolveAsync(query, default).Returns((FoodResolutionResult?)null);
        _provB.ResolveAsync(query, default).Returns((FoodResolutionResult?)null);

        var result = await _sut.ResolveAsync(query, default);

        Assert.That(result, Is.Null);
        await _cache.DidNotReceiveWithAnyArgs().StoreAsync(default!, default!, default);
    }

    [Test]
    public async Task ResolveAsync_NoProviders_CacheMiss_ReturnsNull()
    {
        var sut   = new CentralFoodResolver([], _cache);
        var query = new FoodQuery(Name: "anything");
        _cache.GetAsync(query, default).Returns((FoodResolutionResult?)null);

        var result = await sut.ResolveAsync(query, default);

        Assert.That(result, Is.Null);
    }
}