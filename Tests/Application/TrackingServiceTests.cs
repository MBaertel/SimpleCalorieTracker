using ApplicationServices.EventRouting.Events.EntryLoggerEvents;
using Domain.Foods;
using Domain.Tracking;
using Domain.Types;

namespace Tests.Application
{
    [TestClass]
    public class TrackingServiceTests
    {
        [TestMethod]
        public async Task Intake_snapshots_macros_and_micronutrients()
        {
            var app = new TestApp();
            var food = new Food(Guid.NewGuid(), "Lentils", null, "",
                new Nutrition(116, 9, 20, 0.4m, 1.8m, 0.01m, 8,
                    MicronutrientAmounts.From(new Dictionary<Micronutrient, decimal> { [Micronutrient.Iron] = 3.3m })));
            await app.Consumables.Add(food);
            IntakeLogged? published = null;
            app.Bus.Subscribe<IntakeLogged>(e => { published = e; return Task.CompletedTask; });

            await app.Tracking.AddIntakeEntry(food, 200);
            // Changing the food later must not rewrite the logged entry.
            food.NutritionPer100g = new Nutrition(1, 1, 1, 1, 1, 1, 1);
            await app.Consumables.Update(food);

            var entry = (await app.Tracking.GetTimeSeriesEntries(TestApp.Now)).OfType<IntakeEntry>().Single();
            Assert.AreEqual(232m, entry.CaloriesConsumed);
            Assert.AreEqual(18m, entry.Protein);
            Assert.AreEqual(16m, entry.Fiber);
            Assert.AreEqual(6.6m, entry.Micronutrients.Get(Micronutrient.Iron));
            Assert.IsNotNull(published);
        }

        [TestMethod]
        public async Task Entries_logged_at_the_same_instant_are_kept()
        {
            var app = new TestApp();
            await app.Tracking.AddIntakeEntry(100);
            await app.Tracking.AddIntakeEntry(200);

            var entries = (await app.Tracking.GetTimeSeriesEntries(TestApp.Now)).OfType<IntakeEntry>().ToList();
            Assert.AreEqual(2, entries.Count);
            Assert.AreEqual(entries[0].Timestamp, entries[1].Timestamp);
        }

        [TestMethod]
        public async Task Logging_into_a_past_day_uses_midday()
        {
            var app = new TestApp();
            var yesterday = TestApp.Now.Date.AddDays(-1);

            var entry = await app.Tracking.AddWeightEntry(80.4m, yesterday);

            Assert.AreEqual(yesterday.AddHours(12), entry.Timestamp);
            Assert.AreEqual(TestApp.Now, (await app.Tracking.AddWeightEntry(80m, TestApp.Now.Date)).Timestamp);
        }

        [TestMethod]
        public async Task Steps_replace_the_days_earlier_count()
        {
            var app = new TestApp();
            await app.Tracking.SetSteps(TestApp.Now, 3000);
            await app.Tracking.SetSteps(TestApp.Now, 6412);

            var steps = (await app.Tracking.GetTimeSeriesEntries(TestApp.Now)).OfType<StepsEntry>().ToList();
            Assert.AreEqual(1, steps.Count);
            Assert.AreEqual(6412, steps[0].Steps);
        }

        [TestMethod]
        public async Task Exercise_supplement_and_delete()
        {
            var app = new TestApp();
            var vitaminD = new Supplement(Guid.NewGuid(), "Vitamin D3", "tablet",
                MicronutrientAmounts.From(new Dictionary<Micronutrient, decimal> { [Micronutrient.VitaminD] = 20 }));

            var exercise = await app.Tracking.AddExerciseEntry("Cycling, moderate", 245, 30);
            var supplement = await app.Tracking.AddSupplementEntry(vitaminD, 2);

            var entries = (await app.Tracking.GetTimeSeriesEntries(TestApp.Now)).ToList();
            Assert.AreEqual(30, entries.OfType<ExcersizeEntry>().Single().DurationMinutes);
            Assert.AreEqual(40m, entries.OfType<SupplementEntry>().Single().Micronutrients.Get(Micronutrient.VitaminD));

            Assert.IsTrue(await app.Tracking.DeleteEntry(exercise));
            Assert.IsFalse(await app.Tracking.DeleteEntry(exercise));
            Assert.AreEqual(1, (await app.Tracking.GetTimeSeriesEntries(TestApp.Now)).Count());
        }

        [TestMethod]
        public async Task Invalid_values_are_rejected()
        {
            var app = new TestApp();
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => app.Tracking.AddIntakeEntry(0));
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => app.Tracking.AddWeightEntry(-1));
            await Assert.ThrowsExceptionAsync<ArgumentException>(() => app.Tracking.AddExerciseEntry(" ", 10));
        }
    }
}
