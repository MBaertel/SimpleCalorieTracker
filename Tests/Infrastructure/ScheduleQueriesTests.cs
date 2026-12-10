using Domain.Tracking;
using Infrastructure.Services.Queries.EF;
using Infrastructure.Services.Repositories.EF;

namespace Tests.Infrastructure
{
    [TestClass]
    public class ScheduleQueriesTests
    {
        [TestMethod]
        public async Task GetAll_returns_schedule_with_targets()
        {
            var ctx = TestDbFactory.CreateSqliteContext();
            var repo = new EFScheduleRepository(ctx);
            var queries = new EFScheduleQueries(ctx);

            var schedule = new WeeklySchedule("Default", "", new decimal[] { 1800, 2000, 2000, 2000, 2000, 2000, 2200 });
            Assert.IsTrue(await repo.Add(schedule));
            ctx.ChangeTracker.Clear();

            var all = await queries.GetAll();

            Assert.AreEqual(1, all.Count);
            Assert.AreEqual(7, all[0].DailyGoals.Count);
            Assert.AreEqual(2200m, all[0].DailyGoals[DayOfWeek.Saturday]);
        }
    }
}
