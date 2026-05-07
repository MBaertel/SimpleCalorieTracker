using Avalonia.Headless;
using CalorieTracker.Application.Common;
using CalorieTracker.Application.Foods;
using CalorieTracker.Application.Goals;
using CalorieTracker.Application.Tracking;
using CalorieTracker.Domain.Repositories;
using CalorieTracker.Infrastructure.FoodResolution;
using CalorieTracker.Infrastructure.Services.Repositories.Mocking;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace CalorieTracker.E2E.Tests;

/// <summary>
/// Base for all E2E tests. Provides a headless Avalonia session and a service provider
/// wired with in-memory repositories and real application services.
/// </summary>
public abstract class E2ETestBase
{
    protected HeadlessUnitTestSession Session { get; private set; } = null!;
    protected IServiceProvider Services  { get; private set; } = null!;

    [SetUp]
    public virtual void SetUp()
    {
        Session  = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(E2ETestBase).Assembly);
        Services = BuildServices();
    }

    [TearDown]
    public virtual void TearDown()
    {
        (Services as IDisposable)?.Dispose();
        Session.Dispose();
    }

    protected Task DispatchAsync(Action action) =>
        Session.Dispatch(action, CancellationToken.None);

    protected Task<T> DispatchAsync<T>(Func<Task<T>> action) =>
        Session.Dispatch(action, CancellationToken.None);

    private static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();

        services.AddSingleton<IConsumableRepository, MockConsumableRepository>();
        services.AddSingleton<ITrackingRepository,   MockTrackingRepository>();
        services.AddSingleton<IScheduleRepository,   MockScheduleRepository>();

        services.AddSingleton<IEventBus, AsyncEventBus>();

        services.AddSingleton<IFoodResolutionCache, NullFoodResolutionCache>();
        services.AddSingleton<IEnumerable<IFoodProvider>>(_ => []);
        services.AddSingleton<CascadingFoodResolver>();
        services.AddSingleton<IExternalFoodResolver, ExternalFoodResolver>();

        services.AddSingleton<IFoodService,     FoodService>();
        services.AddSingleton<ITrackingService, TrackingService>();
        services.AddSingleton<IGoalService,     GoalService>();

        return services.BuildServiceProvider();
    }
}