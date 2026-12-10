using ApplicationLibrary.HealthPlan;
using Domain.Health;

namespace Tests.Application.HealthPlan
{
    /// <summary>Boundaries and less common paths of <see cref="PlanInputs"/>, <see cref="EnergyCalculator"/> and <see cref="MacroCalculator"/>.</summary>
    [TestClass]
    public class PlanCalculatorEdgeTests
    {
        private static readonly DateTime Today = TestApp.Now.Date;

        private static string[] Fields(HealthProfile profile, decimal? weight = 70) =>
            PlanInputs.Check(profile, weight, Today).Select(x => x.Field).ToArray();

        [TestMethod]
        public void A_complete_profile_needs_nothing()
        {
            Assert.AreEqual(0, Fields(PlanProfiles.Female()).Length);
        }

        [TestMethod]
        [DataRow(2014, 6, 15)] // 12
        [DataRow(1915, 1, 1)]  // 111
        public void Ages_outside_13_to_110_are_rejected(int year, int month, int day)
        {
            var profile = PlanProfiles.Female();
            profile.BirthDate = new DateTime(year, month, day);
            CollectionAssert.AreEqual(new[] { PlanInputs.BirthDate }, Fields(profile));
        }

        [TestMethod]
        [DataRow(99.9)]
        [DataRow(250.1)]
        public void Heights_outside_100_to_250_cm_are_rejected(double height)
        {
            var profile = PlanProfiles.Female();
            profile.HeightCm = (decimal)height;
            CollectionAssert.AreEqual(new[] { PlanInputs.HeightCm }, Fields(profile));
        }

        [TestMethod]
        [DataRow(29.9)]
        [DataRow(400.1)]
        public void Weights_outside_30_to_400_kg_are_rejected(double weight)
        {
            CollectionAssert.Contains(Fields(PlanProfiles.Female(), (decimal)weight), PlanInputs.CurrentWeightKg);
        }

        [TestMethod]
        [DataRow(2.9)]
        [DataRow(70.1)]
        public void Body_fat_values_outside_3_to_70_percent_are_rejected(double value)
        {
            var current = PlanProfiles.Female();
            current.BodyFatPercent = (decimal)value;
            CollectionAssert.AreEqual(new[] { PlanInputs.BodyFatPercent }, Fields(current));

            var target = PlanProfiles.Female();
            target.TargetBodyFatPercent = (decimal)value;
            CollectionAssert.AreEqual(new[] { PlanInputs.TargetBodyFatPercent }, Fields(target));
        }

        [TestMethod]
        [DataRow(29)]
        [DataRow(401)]
        public void Target_weights_outside_30_to_400_kg_are_rejected(int target)
        {
            var profile = PlanProfiles.Female();
            profile.TargetWeightKg = target;
            CollectionAssert.AreEqual(new[] { PlanInputs.TargetWeightKg }, Fields(profile));
        }

        [TestMethod]
        public void A_body_fat_goal_without_current_body_fat_asks_for_it()
        {
            var profile = PlanProfiles.Female();
            profile.TargetWeightKg = null;
            profile.TargetBodyFatPercent = 25;

            var missing = PlanInputs.Check(profile, 70, Today).Single();

            Assert.AreEqual(PlanInputs.TargetWeightKg, missing.Field);
            StringAssert.Contains(missing.Question, "current body fat");
        }

        [TestMethod]
        [DataRow(-1, 45, PlanInputs.SessionsPerWeek)]
        [DataRow(8, 45, PlanInputs.SessionsPerWeek)]
        [DataRow(3, 9, PlanInputs.MinutesPerSession)]
        [DataRow(3, 241, PlanInputs.MinutesPerSession)]
        public void Training_schedule_must_be_plausible(int sessions, int minutes, string field)
        {
            var profile = PlanProfiles.Female();
            profile.SessionsPerWeek = sessions;
            profile.MinutesPerSession = minutes;
            CollectionAssert.AreEqual(new[] { field }, Fields(profile));
        }

        [TestMethod]
        public void Activity_factors_and_rates_cover_every_level()
        {
            CollectionAssert.AreEqual(new[] { 1.2m, 1.375m, 1.55m, 1.725m, 1.9m },
                Enum.GetValues<ActivityLevel>().Select(EnergyCalculator.ActivityFactor).ToArray());
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => EnergyCalculator.ActivityFactor((ActivityLevel)99));

            CollectionAssert.AreEqual(new[] { 0.25m, 0.5m, 1.0m }, Enum.GetValues<ChangeRate>().Select(r => EnergyCalculator.RatePercentPerWeek(r, true)).ToArray());
            CollectionAssert.AreEqual(new[] { 0.1m, 0.25m, 0.5m }, Enum.GetValues<ChangeRate>().Select(r => EnergyCalculator.RatePercentPerWeek(r, false)).ToArray());
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => EnergyCalculator.RatePercentPerWeek((ChangeRate)99, true));

            Assert.AreEqual(1500m, EnergyCalculator.MinimumKcal(Sex.Male));
            Assert.AreEqual(1200m, EnergyCalculator.MinimumKcal(Sex.Female));
        }

        [TestMethod]
        [DataRow(ActivityLevel.Light, "light")]
        [DataRow(ActivityLevel.Active, "high")]
        [DataRow(ActivityLevel.VeryActive, "very high")]
        public void The_energy_note_names_the_activity_level(ActivityLevel level, string described)
        {
            var profile = PlanProfiles.Female();
            profile.ActivityLevel = level;

            var tdee = EnergyCalculator.Estimate(profile, 70, Today).Notes.Single(x => x.Code == "tdee");

            StringAssert.Contains(tdee.Message, $"for {described} activity");
        }

        [TestMethod]
        public void Direction_without_a_meaningful_target_is_maintain_or_recomposition()
        {
            var noTarget = new HealthProfile();
            Assert.AreEqual(GoalDirection.Maintain, EnergyCalculator.Direction(noTarget, 70));

            var close = new HealthProfile { TargetWeightKg = 69.6m };
            Assert.AreEqual(GoalDirection.Maintain, EnergyCalculator.Direction(close, 70));

            var leaner = new HealthProfile { TargetWeightKg = 70, BodyFatPercent = 25, TargetBodyFatPercent = 20 };
            Assert.AreEqual(GoalDirection.Recomposition, EnergyCalculator.Direction(leaner, 70));

            var barelyLeaner = new HealthProfile { TargetWeightKg = 70, BodyFatPercent = 25, TargetBodyFatPercent = 24.6m };
            Assert.AreEqual(GoalDirection.Maintain, EnergyCalculator.Direction(barelyLeaner, 70));
        }

        [TestMethod]
        public void Maintaining_keeps_energy_use_and_has_no_eta()
        {
            var profile = PlanProfiles.Female();
            profile.TargetWeightKg = 70;

            var estimate = EnergyCalculator.Estimate(profile, 70, Today);

            Assert.AreEqual(GoalDirection.Maintain, estimate.Direction);
            Assert.AreEqual(Math.Round(estimate.Tdee / 10) * 10, estimate.TargetKcal);
            Assert.IsNull(estimate.EstimatedTargetDate);
            Assert.AreEqual($"Target {estimate.TargetKcal:N0} kcal.", estimate.Notes.Single(x => x.Code == "rate").Message);
        }

        [TestMethod]
        public void Fast_gain_warns_and_sets_an_eta()
        {
            var profile = PlanProfiles.Male();
            profile.Rate = ChangeRate.Fast;

            var estimate = EnergyCalculator.Estimate(profile, 70, Today);

            Assert.AreEqual(GoalDirection.Gain, estimate.Direction);
            Assert.IsTrue(estimate.WeeklyChangeKg > 0);
            Assert.IsNotNull(estimate.EstimatedTargetDate);
            Assert.IsTrue(estimate.Notes.Any(x => x.Code == "fastGain" && x.Kind == PlanNoteKind.Warning));
        }

        [TestMethod]
        public void A_positive_adjustment_raises_the_target()
        {
            var profile = PlanProfiles.Female();
            var baseline = EnergyCalculator.Estimate(profile, 70, Today);
            profile.CalorieAdjustment = 100;

            var adjusted = EnergyCalculator.Estimate(profile, 70, Today);

            Assert.AreEqual(baseline.TargetKcal + 100, adjusted.TargetKcal);
            Assert.AreEqual(100m, adjusted.Adjustment);
            StringAssert.Contains(adjusted.Notes.Single(x => x.Code == "adjusted").Message, "faster");
            // The expected change is measured against energy use plus the adjustment: unchanged.
            Assert.AreEqual(baseline.WeeklyChangeKg, adjusted.WeeklyChangeKg);
        }

        [TestMethod]
        public void A_calorie_floor_above_energy_use_gives_no_eta()
        {
            // Small, older and sedentary: energy use is below the 1200 kcal floor.
            var profile = new HealthProfile
            {
                Sex = Sex.Female, BirthDate = new DateTime(1946, 1, 1), HeightCm = 150,
                ActivityLevel = ActivityLevel.Sedentary, TargetWeightKg = 40,
            };

            var estimate = EnergyCalculator.Estimate(profile, 45, Today);

            Assert.AreEqual(GoalDirection.Lose, estimate.Direction);
            Assert.AreEqual(1200m, estimate.TargetKcal);
            Assert.IsTrue(estimate.WeeklyChangeKg > 0);
            Assert.IsNull(estimate.EstimatedTargetDate);
            Assert.IsFalse(estimate.Notes.Single(x => x.Code == "rate").Message.Contains("reaching"));
            CollectionAssert.IsSubsetOf(new[] { "calorieFloor", "lowTargetBmi" }, estimate.Notes.Select(x => x.Code).ToArray());
        }

        [TestMethod]
        [DataRow(Sex.Male, 7.5, "men")]
        [DataRow(Sex.Female, 14, "women")]
        public void Very_low_body_fat_goals_warn(Sex sex, double targetBodyFat, string who)
        {
            var profile = sex == Sex.Male ? PlanProfiles.Male() : PlanProfiles.Female();
            profile.BodyFatPercent = 20;
            profile.TargetBodyFatPercent = (decimal)targetBodyFat;

            var warning = EnergyCalculator.Estimate(profile, 75, Today).Notes.Single(x => x.Code == "lowTargetBodyFat");

            Assert.AreEqual(PlanNoteKind.Warning, warning.Kind);
            StringAssert.Contains(warning.Message, who);
        }

        [TestMethod]
        public void Teenagers_are_told_to_see_a_doctor()
        {
            var profile = PlanProfiles.Female();
            profile.BirthDate = new DateTime(2010, 1, 1);

            Assert.IsTrue(EnergyCalculator.Estimate(profile, 70, Today).Notes.Any(x => x.Code == "minor"));
            Assert.IsFalse(EnergyCalculator.Estimate(PlanProfiles.Female(), 70, Today).Notes.Any(x => x.Code == "minor"));
        }

        [TestMethod]
        public void Protein_without_height_uses_body_weight()
        {
            var profile = PlanProfiles.Female();
            profile.HeightCm = null;

            var macros = MacroCalculator.Calculate(profile, 70, 1800, GoalDirection.Lose);

            Assert.AreEqual(126m, macros.ProteinGrams); // 1.8 g/kg × 70 kg
            StringAssert.Contains(macros.Notes.Single(x => x.Code == "protein").Message, "of body weight, higher to keep muscle");
        }

        [TestMethod]
        public void Protein_per_kg_depends_on_direction_and_goal()
        {
            var female = PlanProfiles.Female(); // body composition
            var male = PlanProfiles.Male();     // muscle mass

            // Maintaining: 1.6, or 1.8 when building muscle.
            Assert.AreEqual(96m, MacroCalculator.Calculate(female, 60, 2000, GoalDirection.Maintain).ProteinGrams);
            Assert.AreEqual(126m, MacroCalculator.Calculate(male, 70, 2600, GoalDirection.Maintain).ProteinGrams);
            // Gaining without a muscle goal: 1.8, and no "keep muscle" remark.
            var gain = MacroCalculator.Calculate(female, 60, 2200, GoalDirection.Gain);
            Assert.AreEqual(108m, gain.ProteinGrams);
            Assert.IsFalse(gain.Notes.Single(x => x.Code == "protein").Message.Contains("losing"));
            // Gaining with a muscle goal: 2.0.
            Assert.AreEqual(140m, MacroCalculator.Calculate(male, 70, 2800, GoalDirection.Gain).ProteinGrams);
            // Lean mass known, maintaining, no muscle goal: 2.0 g/kg of lean mass.
            female.BodyFatPercent = 30;
            Assert.AreEqual(98m, MacroCalculator.Calculate(female, 70, 2000, GoalDirection.Maintain).ProteinGrams);
        }

        [TestMethod]
        public void Very_low_calories_leave_no_room_for_carbs()
        {
            var macros = MacroCalculator.Calculate(PlanProfiles.Female(), 70, 800, GoalDirection.Lose);

            Assert.AreEqual(0m, macros.CarbsGrams);
            Assert.AreEqual(41m, macros.FatGrams); // the minimum: 0.6 g/kg of the 68 kg reference
            Assert.IsTrue(macros.Notes.Any(x => x.Code == "lowCarbs" && x.Kind == PlanNoteKind.Warning));
        }
    }
}
