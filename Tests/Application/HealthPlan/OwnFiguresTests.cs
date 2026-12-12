using ApplicationLibrary.HealthPlan;
using ApplicationLibrary.HealthPlan.Agent;
using Domain.Health;
using Domain.Tracking;

namespace Tests.Application.HealthPlan
{
    /// <summary>Figures the user knows (maintenance calories, a measured BMR, their own pace) replace the estimates.</summary>
    [TestClass]
    public class OwnFiguresTests
    {
        // Female(): 70 kg → BMR 1 390 (Mifflin-St Jeor) × 1.55 = 2 154 kcal; medium pace 0.35 kg/week = −385 kcal.

        [TestMethod]
        public void Maintenance_calories_replace_bmr_times_activity_and_make_activity_optional()
        {
            var profile = PlanProfiles.Female();
            profile.ActivityLevel = null;
            profile.MaintenanceKcal = 2400;

            Assert.AreEqual(0, PlanInputs.Check(profile, 70, TestApp.Now).Count);
            var energy = EnergyCalculator.Estimate(profile, 70, TestApp.Now);

            Assert.AreEqual(1390m, energy.Bmr);
            Assert.AreEqual(2400m, energy.Tdee);
            Assert.AreEqual(2020m, energy.TargetKcal); // 2 400 − 385, rounded to 10
            StringAssert.Contains(energy.Notes.Single(x => x.Code == "tdee").Message, "your own maintenance figure");
        }

        [TestMethod]
        public void A_measured_bmr_replaces_the_formula()
        {
            var profile = PlanProfiles.Female();
            profile.MeasuredBmrKcal = 1500;

            var energy = EnergyCalculator.Estimate(profile, 70, TestApp.Now);

            Assert.AreEqual(1500m, energy.Bmr);
            Assert.AreEqual("measured", energy.BmrFormula);
            Assert.AreEqual(2325m, energy.Tdee); // 1 500 × 1.55
        }

        [TestMethod]
        public void An_own_pace_replaces_the_preset_rate()
        {
            var profile = PlanProfiles.Female();
            profile.WeeklyChangeKg = 0.2m;
            var gentle = EnergyCalculator.Estimate(profile, 70, TestApp.Now);
            Assert.AreEqual(1930m, gentle.TargetKcal); // 2 154 − 220
            Assert.AreEqual(-0.2m, gentle.WeeklyChangeKg);
            Assert.IsFalse(gentle.Notes.Any(x => x.Code == "fastLoss"));

            profile.WeeklyChangeKg = 0.7m; // 1 % of body weight
            var fast = EnergyCalculator.Estimate(profile, 70, TestApp.Now);
            // The safety cap still applies: at most a 25 % deficit (2 154 − 538.5).
            Assert.AreEqual(1620m, fast.TargetKcal);
            Assert.IsTrue(fast.Notes.Any(x => x.Code == "fastLoss"));
            StringAssert.Contains(fast.Notes.Single(x => x.Code == "deficitCapped").Message, "kg per week");

            profile.TargetWeightKg = 80;
            profile.WeeklyChangeKg = 0.4m;
            var gain = EnergyCalculator.Estimate(profile, 70, TestApp.Now);
            Assert.AreEqual(GoalDirection.Gain, gain.Direction);
            Assert.AreEqual(0.4m, gain.WeeklyChangeKg);
            Assert.IsTrue(gain.Notes.Any(x => x.Code == "fastGain")); // above 0.5 % of body weight
        }

        [TestMethod]
        public void Implausible_own_figures_are_asked_for_again()
        {
            var profile = PlanProfiles.Female();
            profile.MaintenanceKcal = 500;
            profile.MeasuredBmrKcal = 5000;
            profile.WeeklyChangeKg = 2;

            var fields = PlanInputs.Check(profile, 70, TestApp.Now).Select(x => x.Field).ToList();

            CollectionAssert.AreEquivalent(new[] { PlanInputs.MeasuredBmrKcal, PlanInputs.MaintenanceKcal, PlanInputs.WeeklyChangeKg }, fields);
        }

        [TestMethod]
        public async Task Macros_follow_a_calorie_target_set_by_hand()
        {
            var app = new TestApp();
            await app.Tracking.AddWeightEntry(70);
            var proposal = await app.HealthPlan.PreviewAsync(PlanProfiles.Female());

            var goals = await app.HealthPlan.ApplyAsync(proposal, new PlanApplyOptions
            {
                Overrides = new Dictionary<GoalTargets, decimal> { [GoalTargets.Calories] = 2200 },
            });

            var expected = proposal.MacrosFor(2200)!;
            Assert.AreEqual(2200m, goals.CaloriesPerDay);
            Assert.AreEqual(expected.CarbsGrams, goals.CarbsGrams);
            Assert.AreEqual(expected.FatGrams, goals.FatGrams);
            Assert.AreNotEqual(proposal.Macros!.CarbsGrams, goals.CarbsGrams);
            Assert.AreEqual(GoalTargets.Calories, goals.LockedTargets);
            Assert.AreEqual(0.04m, proposal.WeeklyChangeAt(2200)); // (2 200 − 2 154) × 7 / 7 700

            // A recalculation keeps the macros in line with the locked calories.
            await app.Tracking.AddWeightEntry(69);
            await app.HealthPlan.RecalculateAsync();
            var after = await app.Goals.GetGoalsAsync();
            Assert.AreEqual(2200m, after.CaloriesPerDay);
            var recalculated = await app.HealthPlan.PreviewAsync((await app.HealthPlan.GetProfileAsync())!);
            Assert.AreEqual(recalculated.MacrosFor(2200)!.CarbsGrams, after.CarbsGrams);
        }

        [TestMethod]
        public async Task The_assistant_can_set_and_clear_own_figures()
        {
            var app = new TestApp();
            var set = await app.Tools.UpdateProfileAsync(new ProfileUpdate { MaintenanceKcal = 2500, MeasuredBmrKcal = 1600, WeeklyChangeKg = 0.3m });
            Assert.AreEqual(2500m, set.Profile.MaintenanceKcal);
            Assert.AreEqual(1600m, set.Profile.MeasuredBmrKcal);
            Assert.AreEqual(0.3m, set.Profile.WeeklyChangeKg);
            Assert.IsFalse(set.MissingInputs.Any(x => x.Field == PlanInputs.ActivityLevel));

            // Picking a preset pace drops the own one; Clear removes the others.
            var cleared = await app.Tools.UpdateProfileAsync(new ProfileUpdate
            {
                Rate = ChangeRate.Slow,
                Clear = new() { PlanInputs.MaintenanceKcal, PlanInputs.MeasuredBmrKcal },
            });
            Assert.IsNull(cleared.Profile.WeeklyChangeKg);
            Assert.AreEqual(ChangeRate.Slow, cleared.Profile.Rate);
            Assert.IsNull(cleared.Profile.MaintenanceKcal);
            Assert.IsNull(cleared.Profile.MeasuredBmrKcal);
            Assert.IsTrue(cleared.MissingInputs.Any(x => x.Field == PlanInputs.ActivityLevel));

            Assert.ThrowsException<ArgumentException>(() => new ProfileUpdate { Clear = new() { PlanInputs.Sex } }.ApplyTo(null));
        }
    }
}
