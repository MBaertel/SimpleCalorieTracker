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
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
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
        public FakeOnlineDatabase(FoodKind kind = FoodKind.Packaged, string name = "Fake DB")
        {
            Kind = kind;
            Name = name;
        }

        /// <summary>Products by barcode (or any key for raw foods).</summary>
        public Dictionary<string, Food> Products { get; } = new();
        /// <summary>Household measures that only the details have (added on import, like USDA's).</summary>
        public Dictionary<string, List<Serving>> Details { get; } = new();
        public int BarcodeLookups { get; private set; }
        public int Completions { get; private set; }
        public string Name { get; }
        public FoodKind Kind { get; }

        public Task<Food?> GetByBarcode(string barcode, CancellationToken cancellationToken = default)
        {
            BarcodeLookups++;
            return Task.FromResult(Kind == FoodKind.Packaged && Products.TryGetValue(barcode, out var food) ? Copy(food) : null);
        }

        public Task<IReadOnlyList<Food>> Search(string query, int maxResults = 20, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Food>>(Products.Values.Where(x => x.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).Select(Copy).ToList());

        public Task<Food> CompleteAsync(Food food, CancellationToken cancellationToken = default)
        {
            Completions++;
            if (food.SourceId != null && Details.TryGetValue(food.SourceId, out var portions))
                foreach (var portion in portions) food.AddHouseholdMeasure(1, portion.Label, portion.Grams);
            return Task.FromResult(food);
        }

        /// <summary>A fresh instance each time, like a real API.</summary>
        private static Food Copy(Food food) =>
            new(Guid.NewGuid(), food.Name, food.Description, food.ImageUri, food.NutritionPer100g, food.Barcode, food.Serving, food.Kind)
            {
                PackageGrams = food.PackageGrams,
                DensityGramsPerMl = food.DensityGramsPerMl,
                Portions = food.Portions.ToList(),
                SourceId = food.SourceId,
            };
    }

    /// <summary>The application services wired to a fresh in-memory SQLite database.</summary>
    internal sealed class TestApp
    {
        public static readonly DateTime Now = new(2026, 12, 10, 18, 0, 0);

        /// <param name="cacheCapacity">How many online results the device keeps (the app keeps 2000).</param>
        public TestApp(DateTime? now = null, int cacheCapacity = EFOnlineFoodCache.DefaultCapacity)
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
            RawOnline = new FakeOnlineDatabase(FoodKind.Raw, "Fake USDA");
            // The cache uses its own contexts. Like the app's (own connections to the same file), it mustn't share a
            // connection with the other services, which may run at the same time: its own in-memory database.
            var cacheConnection = new SqliteConnection("Filename=:memory:");
            cacheConnection.Open();
            var cacheOptions = new DbContextOptionsBuilder<CalorieDbContext>().UseSqlite(cacheConnection).Options;
            using (var cacheDb = new CalorieDbContext(cacheOptions)) cacheDb.Database.Migrate();
            OnlineCache = new EFOnlineFoodCache(() => new CalorieDbContext(cacheOptions), cacheCapacity);
            Lookup = new FoodLookupService(Consumables, ConsumableQueries, new IOnlineFoodDatabase[] { Online, RawOnline }, OnlineCache);
            Supplements = new EFSupplementRepository(Db);
            SupplementQueries = new EFSupplementQueries(Db);
            Library = new ExerciseLibraryService(new EFExerciseLibraryRepository(Db), new EFExerciseLibraryQueries(Db));
            HealthProfiles = new EFHealthProfileRepository(Db);
            HealthPlan = new HealthPlanService(HealthProfiles, Goals, Plan, new EFExerciseLibraryQueries(Db), TrackingQueries, Bus, Clock);
            new HealthPlanCoordinator(Bus, HealthPlan).Start();
            CheckIns = new TrainingCheckInService(HealthPlan, Plan, new EFExerciseLibraryQueries(Db), TrackingQueries, Clock);
            Tools = new HealthPlanTools(HealthPlan, Goals, Library, Tracking, CheckIns, Plan, Clock);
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
        /// <summary>The raw-ingredient source (like USDA).</summary>
        public FakeOnlineDatabase RawOnline { get; }
        public FoodLookupService Lookup { get; }
        public EFOnlineFoodCache OnlineCache { get; }
        public EFSupplementRepository Supplements { get; }
        public EFSupplementQueries SupplementQueries { get; }
        public ExerciseLibraryService Library { get; }
        public EFHealthProfileRepository HealthProfiles { get; }
        public HealthPlanService HealthPlan { get; }
        public TrainingCheckInService CheckIns { get; }
        public HealthPlanTools Tools { get; }
    }
}
