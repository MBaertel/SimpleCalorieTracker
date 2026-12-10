using Domain.Tracking;
using Infrastructure.Services.Queries.EF;
using Infrastructure.Services.Repositories.EF;

namespace Tests.Infrastructure
{
    [TestClass]
    public class TrackingQueriesTests
    {
        private static readonly DateTime Day = new(2026, 1, 15);

        private static (EFTrackingRepository repo, EFTrackingQueries queries) Create()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            return (new EFTrackingRepository(ctx), new EFTrackingQueries(ctx));
        }

        [TestMethod]
        public async Task GetCalorieTotals_sums_range_only()
        {
            var (repo, queries) = Create();
            await repo.Add(new IntakeEntry { Timestamp = Day.AddHours(8), CaloriesConsumed = 300.5m, Note = "" });
            await repo.Add(new IntakeEntry { Timestamp = Day.AddHours(12), CaloriesConsumed = 700m, Note = "" });
            await repo.Add(new IntakeEntry { Timestamp = Day.AddDays(1).AddHours(8), CaloriesConsumed = 999m, Note = "" });
            await repo.Add(new ExcersizeEntry { Timestamp = Day.AddHours(18), CaloriesBurned = 250m, Note = "" });

            var totals = await queries.GetCalorieTotals(Day, Day.AddDays(1).AddTicks(-1));

            Assert.AreEqual(1000.5m, totals.Consumed);
            Assert.AreEqual(250m, totals.Burned);
        }

        [TestMethod]
        public async Task GetEntries_merges_types_ordered_by_time()
        {
            var (repo, queries) = Create();
            await repo.Add(new WeightEntry { Timestamp = Day.AddHours(7), WeightKg = 80m, Note = "" });
            await repo.Add(new ExcersizeEntry { Timestamp = Day.AddHours(18), CaloriesBurned = 250m, Note = "" });
            await repo.Add(new IntakeEntry { Timestamp = Day.AddHours(12), CaloriesConsumed = 700m, Note = "" });

            var entries = await queries.GetEntries(Day, Day.AddDays(1).AddTicks(-1));

            CollectionAssert.AreEqual(
                new[] { typeof(WeightEntry), typeof(IntakeEntry), typeof(ExcersizeEntry) },
                entries.Select(x => x.GetType()).ToArray());
        }
    }
}
