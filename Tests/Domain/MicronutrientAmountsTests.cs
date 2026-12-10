using Domain.Types;

namespace Tests.Domain
{
    [TestClass]
    public class MicronutrientAmountsTests
    {
        private static MicronutrientAmounts Of(params (Micronutrient, decimal)[] values) =>
            MicronutrientAmounts.From(values.Select(x => new KeyValuePair<Micronutrient, decimal>(x.Item1, x.Item2)));

        [TestMethod]
        public void Addition_is_a_union()
        {
            var sum = Of((Micronutrient.Iron, 2), (Micronutrient.Zinc, 1)) + Of((Micronutrient.Iron, 3), (Micronutrient.VitaminC, 10));

            Assert.AreEqual(5m, sum.Get(Micronutrient.Iron));
            Assert.AreEqual(1m, sum.Get(Micronutrient.Zinc));
            Assert.AreEqual(10m, sum.Get(Micronutrient.VitaminC));
            Assert.IsNull(sum.Get(Micronutrient.Calcium));
        }

        [TestMethod]
        public void Scaling_and_default_nutrition()
        {
            Assert.AreEqual(1m, (Of((Micronutrient.Iron, 4)) * 0.25m).Get(Micronutrient.Iron));
            Assert.IsTrue(default(Nutrition).Micronutrients.IsEmpty);
            Assert.IsTrue((default(Nutrition) * 2 + default(Nutrition)).Micronutrients.IsEmpty);
        }

        [TestMethod]
        public void Catalog_has_21_nutrients_and_sodium_is_a_limit()
        {
            Assert.AreEqual(21, Micronutrients.All.Count);
            Assert.AreEqual(Enum.GetValues<Micronutrient>().Length, Micronutrients.All.Select(x => x.Nutrient).Distinct().Count());
            Assert.IsTrue(Micronutrients.Get(Micronutrient.Sodium).IsUpperLimit);
            Assert.AreEqual(400m, Micronutrients.SodiumMgFromSaltGrams(1));
        }
    }
}
