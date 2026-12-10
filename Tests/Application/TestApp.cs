using ApplicationLibrary.ExercisePlan;
using ApplicationLibrary.Foods;
using ApplicationLibrary.Goals;
using ApplicationLibrary.HealthPlan;
using ApplicationLibrary.HealthPlan.Agent;
using ApplicationLibrary.TrackingService;
using ApplicationServices.DailySummary;
using ApplicationServices.EventRouting.Services;
using Domain.Foods;
using Infrastructure.Persistence;
using Infrastructure.Services.Queries.EF;
using Infrastructure.Services.Repositories.EF;
using Tests.Infrastructure;

namespace Tests.Application
{
    /// <summary>A fixed "now" in a UTC local zone, so day boundaries are predictable.</summary>
    internal sealed class FixedClock : TimeProvider
    {
        private DateTimeOffset _now;
        public FixedClock(DateTime now) => _now = new DateTimeOffset(now, TimeSpan.Zero);
        /// <summary>Moves "now" forward, e.g. to the next day.</summary>
        public void Advance(TimeSpan by) => _now += by;
        public override DateTimeOffset GetUtcNow() => _now;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    internal sealed class FakeOnlineDatabase : IOnlineFoodDatabase
    {
        public Dictionary<string, Food> Products { get; } = new();
        public int BarcodeLookups { get; private set; }
        public string Name => "Fake DB";

        public Task<Food?> GetByBarcode(string barcode, CancellationToken cancellationToken = default)
        {
            BarcodeLookups++;
            // A fresh instance each time, like a real API.
            return Task.FromResult(Products.TryGetValue(barcode, out var food)
                ? new Food(Guid.NewGuid(), food.Name, food.Description, food.ImageUri, food.NutritionPer100g, food.Barcode, food.Serving)
                : null);
        }

        public Task<IReadOnlyList<Food>> Search(string query, int maxResults = 20, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Food>>(Products.Values.Where(x => x.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList());
    }

    /// <summary>The application services wired to a fresh in-memory SQLite database.</summary>
    internal sealed class TestApp
    {
        public static readonly DateTime Now = new(2026, 12, 10, 18, 0, 0);

        public TestApp(DateTime? now = null)
        {
            Clock = new FixedClock(now ?? Now);
            Db = TestDbFactory.CreateSqliteContext();
            Consumables = new EFConsumableRepository(Db);
            ConsumableQueries = new EFConsumableQueries(Db);
            TrackingRepository = new EFTrackingRepository(Db);
            TrackingQueries = new EFTrackingQueries(Db);
            Bus = new AsyncEventBus();
            Goals = new GoalService(new EFGoalRepository(Db), Bus, Clock);
            // Like the app's startup: the defaults apply from the first day of use.
            Goals.EnsureStartedAsync().GetAwaiter().GetResult();
            Tracking = new DefaultTrackingService(TrackingRepository, TrackingQueries, Bus, Clock);
            Summaries = new DailySummaryService(TrackingQueries, Goals);
            Plan = new ExercisePlanService(new EFExercisePlanRepository(Db), new EFExercisePlanQueries(Db), TrackingQueries, Tracking, Clock);
            Online = new FakeOnlineDatabase();
            Lookup = new FoodLookupService(Consumables, ConsumableQueries, Online);
            Supplements = new EFSupplementRepository(Db);
            SupplementQueries = new EFSupplementQueries(Db);
            Library = new ExerciseLibraryService(new EFExerciseLibraryRepository(Db), new EFExerciseLibraryQueries(Db));
            HealthProfiles = new EFHealthProfileRepository(Db);
            HealthPlan = new HealthPlanService(HealthProfiles, Goals, Plan, new EFExerciseLibraryQueries(Db), TrackingQueries, Bus, Clock);
            new HealthPlanCoordinator(Bus, HealthPlan).Start();
            Tools = new HealthPlanTools(HealthPlan, Goals, Library, Tracking);
        }

        public FixedClock Clock { get; }
        public CalorieDbContext Db { get; }
        public EFConsumableRepository Consumables { get; }
        public EFConsumableQueries ConsumableQueries { get; }
        public EFTrackingRepository TrackingRepository { get; }
        public EFTrackingQueries TrackingQueries { get; }
        public AsyncEventBus Bus { get; }
        public GoalService Goals { get; }
        public DefaultTrackingService Tracking { get; }
        public DailySummaryService Summaries { get; }
        public ExercisePlanService Plan { get; }
        public FakeOnlineDatabase Online { get; }
        public FoodLookupService Lookup { get; }
        public EFSupplementRepository Supplements { get; }
        public EFSupplementQueries SupplementQueries { get; }
        public ExerciseLibraryService Library { get; }
        public EFHealthProfileRepository HealthProfiles { get; }
        public HealthPlanService HealthPlan { get; }
        public HealthPlanTools Tools { get; }
    }
}
