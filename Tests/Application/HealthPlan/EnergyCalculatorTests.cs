using ApplicationLibrary.HealthPlan;
using Domain.Health;

namespace Tests.Application.HealthPlan
{
    [TestClass]
    public class EnergyCalculatorTests
    {
        private static readonly DateTime Today = TestApp.Now.Date;

        [TestMethod]
        public void Mifflin_st_jeor_for_women_and_men()
        {
            // 10 × 70 + 6.25 × 165 − 5 × 36 − 161
            Assert.AreEqual(1390.25m, EnergyCalculator.Bmr(Sex.Female, 70, 165, 36, null, out var formula));
            Assert.AreEqual("Mifflin-St Jeor", formula);
            // 10 × 80 + 6.25 × 180 − 5 × 30 + 5
            Assert.AreEqual(1780m, EnergyCalculator.Bmr(Sex.Male, 80, 180, 30, null, out _));
        }

        [TestMethod]
        public void Katch_mcardle_when_body_fat_is_known()
        {
            // 370 + 21.6 × lean mass (80 kg × 0.8)
            Assert.AreEqual(1752.4m, EnergyCalculator.Bmr(Sex.Male, 80, 180, 30, 20, out var formula));
            Assert.AreEqual("Katch-McArdle", formula);
        }

        [TestMethod]
        public void Losing_at_medium_pace_is_half_a_percent_per_week()
        {
            var estimate = EnergyCalculator.Estimate(PlanProfiles.Female(), 70, Today);

            Assert.AreEqual(1390m, estimate.Bmr);
            Assert.AreEqual(2154m, estimate.Tdee); // 1390 × 1.55, rounded to even
            Assert.AreEqual(GoalDirection.Lose, estimate.Direction);
            // 0.35 kg/week ≈ 385 kcal/day below TDEE, rounded to 10.
            Assert.AreEqual(1770m, estimate.TargetKcal);
            Assert.AreEqual(-0.35m, estimate.WeeklyChangeKg);
            // 8 kg at 0.35 kg/week ≈ 23 weeks.
            Assert.IsNotNull(estimate.EstimatedTargetDate);
            Assert.AreEqual(160, (estimate.EstimatedTargetDate!.Value - Today).TotalDays, 1);
        }

        [TestMethod]
        public void Gaining_uses_smaller_rates()
        {
            var profile = PlanProfiles.Male();
            profile.TargetWeightKg = 85;
            var estimate = EnergyCalculator.Estimate(profile, 80, Today);

            Assert.AreEqual(GoalDirection.Gain, estimate.Direction);
            // 0.25 % of 80 kg = 0.2 kg/week = 220 kcal/day over TDEE (1780 × 1.2 = 2136).
            Assert.AreEqual(2360m, estimate.TargetKcal);
            Assert.AreEqual(0.2m, estimate.WeeklyChangeKg, 0.01m);
        }

        [TestMethod]
        public void The_deficit_is_capped_at_a_quarter_of_tdee()
        {
            var profile = PlanProfiles.Male();
            profile.Rate = ChangeRate.Fast;
            var estimate = EnergyCalculator.Estimate(profile, 120, Today);

            // TDEE (1200 + 1125 − 150 + 5) × 1.2 = 2616; 1 % of 120 kg would be 1320 kcal/day, capped at 654.
            Assert.AreEqual(1960m, estimate.TargetKcal);
            CollectionAssert.Contains(estimate.Notes.Select(x => x.Code).ToList(), "deficitCapped");
            CollectionAssert.Contains(estimate.Notes.Select(x => x.Code).ToList(), "fastLoss");
        }

        [TestMethod]
        public void The_target_never_goes_below_the_floor()
        {
            var profile = new HealthProfile
            {
                Sex = Sex.Female, BirthDate = new DateTime(1966, 1, 1), HeightCm = 155,
                ActivityLevel = ActivityLevel.Sedentary, TargetWeightKg = 45, Rate = ChangeRate.Fast,
            };
            var estimate = EnergyCalculator.Estimate(profile, 50, Today);

            Assert.AreEqual(1200m, estimate.TargetKcal);
            CollectionAssert.Contains(estimate.Notes.Select(x => x.Code).ToList(), "calorieFloor");
        }

        [TestMethod]
        public void Maintenance_and_recomposition()
        {
            var profile = PlanProfiles.Female();
            profile.TargetWeightKg = 70;
            var maintain = EnergyCalculator.Estimate(profile, 70, Today);
            Assert.AreEqual(GoalDirection.Maintain, maintain.Direction);
            Assert.AreEqual(2150m, maintain.TargetKcal);
            Assert.IsNull(maintain.EstimatedTargetDate);

            profile.BodyFatPercent = 30;
            profile.TargetBodyFatPercent = 24;
            var recomposition = EnergyCalculator.Estimate(profile, 70, Today);
            Assert.AreEqual(GoalDirection.Recomposition, recomposition.Direction);
            Assert.IsTrue(recomposition.TargetKcal < recomposition.Tdee);
            Assert.IsTrue(recomposition.TargetKcal >= recomposition.Tdee * 0.89m);
        }

        [TestMethod]
        public void Body_fat_target_implies_a_target_weight()
        {
            var profile = new HealthProfile { BodyFatPercent = 25, TargetBodyFatPercent = 20 };

            // 60 kg lean mass at 20 % body fat.
            Assert.AreEqual(75m, profile.WeightForTargetBodyFat(80));
            Assert.AreEqual(75m, profile.EffectiveTargetWeightKg(80));
            Assert.AreEqual(GoalDirection.Lose, EnergyCalculator.Direction(profile, 80));
        }

        [TestMethod]
        public void The_learned_adjustment_is_added()
        {
            var profile = PlanProfiles.Female();
            profile.CalorieAdjustment = -150;
            var estimate = EnergyCalculator.Estimate(profile, 70, Today);

            Assert.AreEqual(1620m, estimate.TargetKcal);
            // The adjustment corrects the TDEE estimate, so the expected rate stays the planned one.
            Assert.AreEqual(-0.35m, estimate.WeeklyChangeKg);
            CollectionAssert.Contains(estimate.Notes.Select(x => x.Code).ToList(), "adjusted");
        }

        [TestMethod]
        public void Implausible_targets_are_flagged()
        {
            var profile = PlanProfiles.Female();
            profile.TargetWeightKg = 48; // BMI 17.6
            var estimate = EnergyCalculator.Estimate(profile, 70, Today);

            CollectionAssert.Contains(estimate.Notes.Where(x => x.Kind == PlanNoteKind.Warning).Select(x => x.Code).ToList(), "lowTargetBmi");
        }

        [TestMethod]
        public void An_incomplete_profile_is_rejected()
        {
            Assert.ThrowsException<InvalidOperationException>(() => EnergyCalculator.Estimate(new HealthProfile(), 70, Today));
        }
    }
}
