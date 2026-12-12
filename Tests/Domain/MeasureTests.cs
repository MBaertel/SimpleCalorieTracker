using Domain.Foods;
using Domain.Types;

namespace Tests.Domain
{
    [TestClass]
    public class MeasureTests : Tests.Presentation.UiTest
    {
        private static Food Flour() => new(Guid.NewGuid(), "Flour", null, "", new Nutrition(364, 10, 76, 1, 0, 0, 3), kind: FoodKind.Raw);

        [TestMethod]
        public void A_food_offers_its_servings_package_weights_and_volumes_if_the_density_is_known()
        {
            var flour = Flour();
            CollectionAssert.AreEqual(new[] { "g", "kg", "oz", "lb" }, flour.Measures.Select(x => x.Name).ToArray());

            flour.DensityGramsPerMl = 0.5283m; // 125 g a cup
            flour.Serving = new Serving("scoop", 30);
            flour.PackageGrams = 1000;
            flour.Portions.Add(new Serving("handful", 40));
            CollectionAssert.AreEqual(new[] { "scoop", "handful", "package", "g", "kg", "oz", "lb", "ml", "l", "tsp", "tbsp", "fl oz", "cup" },
                flour.Measures.Select(x => x.Name).ToArray());
            Assert.AreEqual(125m, Math.Round(flour.Measures.Find("cup")!.Grams));
            Assert.AreEqual(7.8m, Math.Round(flour.Measures.Find("TBSP")!.Grams, 1));
            Assert.AreEqual(MeasureKind.Count, flour.Measures.Find("package")!.Kind);
            Assert.AreEqual(30m, flour.DefaultAmountGrams);
        }

        [TestMethod]
        public void Household_measures_set_the_density_or_become_portions()
        {
            var egg = new Food(Guid.NewGuid(), "Egg", null, "", new Nutrition(143, 12.6m, 0.7m, 9.5m, 0.4m, 0.36m, 0), kind: FoodKind.Raw);
            egg.AddHouseholdMeasure(1, "cup", 243);                    // a plain volume: the density
            egg.AddHouseholdMeasure(1, "large", 50);
            egg.AddHouseholdMeasure(1, "cup", 250, "chopped");          // packs differently: a portion of its own
            egg.AddHouseholdMeasure(0.5m, "tbsp", 7.5m);                // the first volume wins
            egg.AddHouseholdMeasure(1, "large", 55);                    // no duplicates
            egg.AddHouseholdMeasure(0, "medium", 44);                   // nonsense is ignored

            Assert.AreEqual(Math.Round(243 / 236.588m, 6), egg.DensityGramsPerMl);
            CollectionAssert.AreEqual(new[] { "large", "chopped cup" }, egg.Portions.Select(x => x.Label).ToArray());
            Assert.AreEqual(50m, egg.DefaultAmountGrams);
        }

        [TestMethod]
        public void A_qualified_volume_gives_a_density_until_a_plain_one_comes()
        {
            var basil = Flour();
            basil.AddHouseholdMeasure(1, "tsp, leaves", 0.7m);
            Assert.AreEqual(Math.Round(0.7m / 4.92892m, 6), basil.DensityGramsPerMl);
            Assert.AreEqual("tsp, leaves", basil.Portions.Single().Label);
            basil.AddHouseholdMeasure(1, "cup slices", 50);              // still approximate: the first one stays
            Assert.AreEqual(Math.Round(0.7m / 4.92892m, 6), basil.DensityGramsPerMl);
            basil.AddHouseholdMeasure(1, "tbsp", 2.1m);                  // plain: replaces it
            Assert.AreEqual(Math.Round(2.1m / 14.7868m, 6), basil.DensityGramsPerMl);
            basil.AddHouseholdMeasure(1, "cup", 30);                     // the first plain one stays
            Assert.AreEqual(Math.Round(2.1m / 14.7868m, 6), basil.DensityGramsPerMl);
            basil.AddHouseholdMeasure(2, "quart", 1000);
            Assert.AreEqual(Math.Round(2.1m / 14.7868m, 6), basil.DensityGramsPerMl);

            Assert.AreEqual((236.588m, "chopped"), Measures.SplitVolume("cup, chopped"));
            Assert.AreEqual((29.5735m, ""), Measures.SplitVolume("fl oz"));
            Assert.AreEqual((236.588m, "(8 fl oz)"), Measures.SplitVolume("cup (8 fl oz)"));
            Assert.IsNull(Measures.SplitVolume("large"));
            Assert.IsNull(Measures.SplitVolume(""));
        }

        [TestMethod]
        public void A_meal_offers_portions_and_the_whole_recipe()
        {
            var flour = Flour();
            var meal = new Meal(Guid.NewGuid(), "Bread", null, "", new[] { new Ingredient(flour, 500) }, cookedWeightGrams: 800, portions: 4);
            CollectionAssert.AreEqual(new[] { "portion", "whole recipe", "g", "kg", "oz", "lb" }, meal.Measures.Select(x => x.Name).ToArray());
            Assert.AreEqual(200m, meal.Measures.Find("portion")!.Grams);
            CollectionAssert.AreEqual(new[] { "g", "kg", "oz", "lb" }, new Meal(Guid.NewGuid(), "Empty", null, "").Measures.Select(x => x.Name).ToArray());
        }

        [TestMethod]
        public void Amounts_read_naturally()
        {
            Assert.AreEqual("1 cup", new Measure("cup", 81, MeasureKind.Volume).Format(1));
            Assert.AreEqual("1½ cups", new Measure("cup", 81, MeasureKind.Volume).Format(1.5m));
            Assert.AreEqual("⅓ tbsp", new Measure("tbsp", 5, MeasureKind.Volume).Format(1m / 3));
            Assert.AreEqual("2 slices", new Measure("slice", 28, MeasureKind.Count).Format(2));
            Assert.AreEqual("2 boxes", new Measure("box", 28, MeasureKind.Count).Format(2));
            Assert.AreEqual("2 glasses", new Measure("glass", 200, MeasureKind.Count).Format(2));
            Assert.AreEqual("2 oats", new Measure("oats", 10, MeasureKind.Count).Format(2));
            Assert.AreEqual("¾ package", new Measure("package", 400, MeasureKind.Count).Format(0.75m));
            Assert.AreEqual("2 chopped cups", new Measure("chopped cup", 250, MeasureKind.Count).Format(2));
            Assert.AreEqual("2 cup, chopped", new Measure("cup, chopped", 250, MeasureKind.Count).Format(2));
            Assert.AreEqual("2 large eggs", new Measure("large egg", 50, MeasureKind.Count).Format(2));
            Assert.AreEqual("2 fl oz", new Measure("fl oz", 30, MeasureKind.Volume).Format(2));
            Assert.AreEqual("150 g", Measures.Gram.Format(150.4m));
            Assert.AreEqual("2.5 g", Measures.Gram.Format(2.5m));
            Assert.AreEqual("1.23", Measures.FormatQuantity(1.234m));

            var flour = Flour();
            flour.DensityGramsPerMl = 0.5283m;
            Assert.AreEqual("1½ cups", new Ingredient(flour, 187.5m, new Amount(1.5m, "cup")).AmountText);
            Assert.AreEqual("80 g", new Ingredient(flour, 80, Amount.InGrams(80)).AmountText);
            Assert.IsNull(new Ingredient(flour, 80, Amount.InGrams(80)).Amount);
            // A unit the food no longer has still reads as entered.
            Assert.AreEqual("2 pinches", new Ingredient(flour, 1, new Amount(2, "pinch")).AmountText);
        }

        [TestMethod]
        public void Invalid_values_are_refused()
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new Measure("cup", 0, MeasureKind.Volume));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new Amount(0, "cup"));
            Assert.ThrowsException<ArgumentException>(() => new Amount(1, " "));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => Flour().PackageGrams = 0);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => Flour().DensityGramsPerMl = -1);
            Assert.IsNull(Measures.MillilitersIn("cup, chopped"));
            Assert.AreEqual(14.7868m, Measures.MillilitersIn(" Tablespoons. "));
        }
    }
}
