using ApplicationLibrary.HealthPlan;
using Domain.Health;

namespace Tests.Application.HealthPlan
{
    [TestClass]
    public class MacroCalculatorTests
    {
        private static decimal Kcal(MacroTargets m) => m.ProteinGrams * 4 + m.CarbsGrams * 4 + m.FatGrams * 9;

        [TestMethod]
        public void Macros_add_up_to_the_calorie_target()
        {
            var macros = MacroCalculator.Calculate(PlanProfiles.Female(), 70, 1770, GoalDirection.Lose);

            Assert.AreEqual(1770m, Kcal(macros), 15m);
            // 1.8 g/kg of 68 kg (BMI 25 at 165 cm) while losing.
            Assert.AreEqual(123m, macros.ProteinGrams);
        }

        [TestMethod]
        public void Protein_uses_lean_mass_when_body_fat_is_known()
        {
            var profile = PlanProfiles.Male();
            profile.BodyFatPercent = 20;
            var macros = MacroCalculator.Calculate(profile, 80, 2400, GoalDirection.Maintain);

            // 2.2 g/kg of 64 kg lean mass (muscle-building goal).
            Assert.AreEqual(141m, macros.ProteinGrams);
            Assert.AreEqual(2400m, Kcal(macros), 15m);
        }

        [TestMethod]
        public void Fat_never_drops_below_the_minimum()
        {
            var macros = MacroCalculator.Calculate(PlanProfiles.Female(), 70, 1200, GoalDirection.Lose);

            Assert.IsTrue(macros.FatGrams >= 0.6m * 68 - 1);
            Assert.IsTrue(macros.CarbsGrams >= 0);
        }
    }
}
