using Domain.Foods;
using Domain.Health;
using Domain.Tracking;
using Domain.Types;

namespace Tests.Domain
{
    /// <summary>Constructor guards and small defaults of the domain types.</summary>
    [TestClass]
    public class DomainGuardTests
    {
        private static readonly Nutrition Plain = new(100, 10, 10, 2, 1, 0, 1);

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        public void Consumables_supplements_exercises_and_sessions_require_a_name(string? name)
        {
            Assert.ThrowsException<ArgumentException>(() => new Food(Guid.NewGuid(), name!, null, "", Plain));
            Assert.ThrowsException<ArgumentException>(() => new Meal(Guid.NewGuid(), name!, null, ""));
            Assert.ThrowsException<ArgumentException>(() => new Supplement(Guid.NewGuid(), name!, "tablet"));
            Assert.ThrowsException<ArgumentException>(() => new ExerciseDefinition(Guid.NewGuid(), name!, ExerciseCategory.Cardio, MuscleGroups.Legs, 5));
            Assert.ThrowsException<ArgumentException>(() => new PlannedExercise(Guid.NewGuid(), name!, new[] { DayOfWeek.Monday }));
        }

        [TestMethod]
        public void Consumable_trims_the_name_and_treats_a_missing_image_as_empty()
        {
            var food = new Food(Guid.NewGuid(), "  Apple ", "crisp", null!, Plain, barcode: "  4001  ");

            Assert.AreEqual("Apple", food.Name);
            Assert.AreEqual(string.Empty, food.ImageUri);
            Assert.AreEqual("4001", food.Barcode);
            Assert.IsNull(new Food(Guid.NewGuid(), "Pear", null, "", Plain, barcode: "  ").Barcode);
        }

        [TestMethod]
        public void Food_default_amount_is_the_serving_if_any()
        {
            Assert.IsNull(new Food(Guid.NewGuid(), "Rice", null, "", Plain).DefaultAmountGrams);
            Assert.AreEqual(45m, new Food(Guid.NewGuid(), "Bread", null, "", Plain, serving: new Serving("slice", 45)).DefaultAmountGrams);
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(-5)]
        public void Serving_and_ingredient_must_weigh_something(int grams)
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new Serving("slice", grams));
            var food = new Food(Guid.NewGuid(), "Oats", null, "", Plain);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new Ingredient(food, grams));
        }

        [TestMethod]
        public void Ingredient_requires_a_consumable()
        {
            Assert.ThrowsException<ArgumentNullException>(() => new Ingredient(null!, 10));
        }

        [TestMethod]
        public void Meal_without_weight_has_no_default_amount_and_rejects_invalid_portions()
        {
            var empty = new Meal(Guid.NewGuid(), "Nothing yet", null, "", portions: 2);

            Assert.IsNull(empty.PortionGrams);
            Assert.IsNull(empty.DefaultAmountGrams);
            Assert.AreEqual(0m, empty.GetNutrition(100).Calories);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => { empty.Portions = 0; });
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => { empty.CookedWeightGrams = 0; });
        }

        [TestMethod]
        public void Supplement_defaults_the_dose_label_and_amounts()
        {
            var plain = new Supplement(Guid.NewGuid(), " Magnesium ", "  ", null);

            Assert.AreEqual("Magnesium", plain.Name);
            Assert.AreEqual("dose", plain.DoseLabel);
            Assert.IsTrue(plain.PerDose.IsEmpty);
            Assert.IsTrue(plain.GetMicronutrients(3).IsEmpty);

            var named = new Supplement(Guid.NewGuid(), "Zinc", " capsule ",
                MicronutrientAmounts.Empty.With(Micronutrient.Zinc, 10));
            Assert.AreEqual("capsule", named.DoseLabel);
            Assert.AreEqual(20m, named.GetMicronutrients(2).Get(Micronutrient.Zinc));
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        public void Exercise_definition_requires_a_positive_met(int met)
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                new ExerciseDefinition(Guid.NewGuid(), "Rowing", ExerciseCategory.Cardio, MuscleGroups.Back, met));
        }

        [TestMethod]
        public void Exercise_definition_trims_the_name_and_has_category_default_mets()
        {
            var rowing = new ExerciseDefinition(Guid.NewGuid(), " Rowing ", ExerciseCategory.Cardio, MuscleGroups.Back | MuscleGroups.Arms, 7, isBuiltIn: true);

            Assert.AreEqual("Rowing", rowing.Name);
            Assert.IsTrue(rowing.IsBuiltIn);
            Assert.IsTrue(rowing.Works(MuscleGroups.Arms | MuscleGroups.Legs));
            Assert.IsFalse(rowing.Works(MuscleGroups.Legs));
            Assert.AreEqual(7m, ExerciseDefinition.DefaultMet(ExerciseCategory.Cardio));
            Assert.AreEqual(5m, ExerciseDefinition.DefaultMet(ExerciseCategory.Strength));
            Assert.AreEqual(2.5m, ExerciseDefinition.DefaultMet(ExerciseCategory.Mobility));
        }

        [TestMethod]
        public void Exercise_definition_suits_user_only_with_equipment_and_without_stressed_limitations()
        {
            var deadlift = new ExerciseDefinition(Guid.NewGuid(), "Deadlift", ExerciseCategory.Strength, MuscleGroups.Back, 6)
            {
                Equipment = Equipment.Barbell,
                Stresses = Limitations.LowerBack,
            };

            Assert.IsTrue(deadlift.SuitsUser(Equipment.Barbell | Equipment.Dumbbells, Limitations.Knees));
            Assert.IsFalse(deadlift.SuitsUser(Equipment.Dumbbells, Limitations.None));
            Assert.IsFalse(deadlift.SuitsUser(Equipment.Barbell, Limitations.LowerBack));
        }

        [TestMethod]
        public void Micronutrient_info_converts_grams_into_its_unit()
        {
            var iron = Micronutrients.Get(Micronutrient.Iron);
            var vitaminD = Micronutrients.Get(Micronutrient.VitaminD);

            Assert.AreEqual("mg", iron.UnitSymbol);
            Assert.AreEqual("µg", vitaminD.UnitSymbol);
            Assert.AreEqual(2m, iron.FromGrams(0.002m));
            Assert.AreEqual(5m, vitaminD.FromGrams(0.000005m));
        }

        [TestMethod]
        public void Age_counts_only_completed_years()
        {
            var profile = new HealthProfile { BirthDate = new DateTime(1990, 6, 15) };

            Assert.AreEqual(35, profile.AgeOn(new DateTime(2026, 6, 14)));
            Assert.AreEqual(36, profile.AgeOn(new DateTime(2026, 6, 15)));
            Assert.IsNull(new HealthProfile().AgeOn(new DateTime(2026, 6, 15)));
        }

        [TestMethod]
        public void Empty_goal_history_has_no_start_and_no_targets()
        {
            Assert.IsNull(GoalHistory.Empty.StartsOn);
            Assert.IsNull(GoalHistory.Empty.On(new DateTime(2026, 1, 1)));
            Assert.IsNull(GoalHistory.Empty.ForDay(new DateTime(2026, 1, 1)));
        }
    }
}
