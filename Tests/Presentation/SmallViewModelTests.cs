using ApplicationServices.DailySummary;
using Domain.Foods;
using Domain.Tracking;
using Domain.Types;
using Presentation.ViewModels;

namespace Tests.Presentation
{
    [TestClass]
    public class LogExerciseViewModelTests : UiTest
    {
        [TestMethod]
        public async Task Validates_then_logs_and_closes()
        {
            var app = new UiApp();
            var vm = app.Get<LogExerciseViewModel>();

            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("What did you do?", vm.Error);
            Assert.IsTrue(vm.HasError);

            vm.Name = "Cycling";
            vm.Minutes = "0";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Minutes must be a whole number above 0.", vm.Error);

            vm.Minutes = "";
            vm.Calories = "-5";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Calories must be 0 or more.", vm.Error);

            vm.Calories = "";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Enter the duration, the calories burned, or both.", vm.Error);

            vm.Minutes = "40";
            vm.Calories = "320";
            await vm.SaveCommand.RunAsync();

            var logged = (await app.Backend.Tracking.GetTimeSeriesEntries(DateTime.Today)).OfType<ExcersizeEntry>().Single();
            Assert.AreEqual("Cycling", logged.Name);
            Assert.AreEqual(320m, logged.CaloriesBurned);
            Assert.AreEqual(40, logged.DurationMinutes);
            Assert.AreEqual(1, app.Navigation.Pops);
        }
    }

    [TestClass]
    public class MicronutrientsViewModelTests : UiTest
    {
        private static MicronutrientStatus Status(Micronutrient nutrient, decimal amount, double coverage) =>
            new(Micronutrients.Get(nutrient), amount, coverage);

        [TestMethod]
        public void Rows_explain_missing_partial_and_excessive_data()
        {
            var none = MicronutrientItem.From(Status(Micronutrient.Iron, 0, 0));
            Assert.AreEqual("–", none.Value);
            Assert.AreEqual("No data in today's foods", none.Note);

            var partial = MicronutrientItem.From(Status(Micronutrient.Iron, 5.5m, 0.5));
            Assert.AreEqual("5.5", partial.Value);
            Assert.AreEqual(" / 11 mg", partial.Target);
            Assert.AreEqual(0.5, partial.Progress, 0.001);
            Assert.AreEqual("Data for 50 % of today's intake", partial.Note);

            Assert.AreEqual("From supplements; today's foods have no data", MicronutrientItem.From(Status(Micronutrient.Iron, 3, 0)).Note);
            Assert.IsNull(MicronutrientItem.From(Status(Micronutrient.Iron, 22, 1)).Note);
            Assert.AreEqual(1, MicronutrientItem.From(Status(Micronutrient.Iron, 22, 1)).Progress);

            var salty = MicronutrientItem.From(Status(Micronutrient.Sodium, 2600, 1));
            Assert.AreEqual(" / max 2,000 mg", salty.Target);
            Assert.AreEqual("Above the upper limit by 600 mg", salty.Note);
            Assert.IsTrue(salty.IsWarning);
        }

        [TestMethod]
        public async Task Shows_the_chosen_day_and_how_complete_the_data_is()
        {
            var app = new UiApp();
            var vm = app.Get<MicronutrientsViewModel>();

            vm.Show(DateTime.Today.AddHours(15));
            await vm.ActivateAsync();
            StringAssert.StartsWith(vm.Subtitle, "Today · ");
            StringAssert.StartsWith(vm.CoverageText, "None of today's foods");
            Assert.AreEqual(Micronutrients.All.Count, vm.Items.Count);

            await app.Backend.Tracking.AddSupplementEntry(new Supplement(Guid.NewGuid(), "D3", "tablet",
                MicronutrientAmounts.From(new Dictionary<Micronutrient, decimal> { [Micronutrient.VitaminD] = 20 })));
            await vm.ActivateAsync();
            StringAssert.StartsWith(vm.CoverageText, "1 of ");
        }
    }

    [TestClass]
    public class SupplementEditorViewModelTests : UiTest
    {
        [TestMethod]
        public async Task Builds_a_new_supplement_nutrient_by_nutrient()
        {
            var app = new UiApp();
            var vm = app.Get<SupplementEditorViewModel>();
            vm.StartNew();
            Assert.AreEqual("Add supplement", vm.Title);
            Assert.IsFalse(vm.IsExisting);

            vm.AddNutrientCommand.Execute(null);
            Assert.AreEqual("Pick a nutrient.", vm.Error);

            vm.SelectedNutrient = Micronutrients.All.ToList().FindIndex(x => x.Nutrient == Micronutrient.VitaminD);
            Assert.AreEqual("µg", vm.UnitText);
            vm.AddNutrientCommand.Execute(null);
            Assert.AreEqual("Enter the amount per dose.", vm.Error);

            vm.Amount = "10";
            vm.AddNutrientCommand.Execute(null);
            // Adding the same nutrient again replaces it.
            vm.SelectedNutrient = Micronutrients.All.ToList().FindIndex(x => x.Nutrient == Micronutrient.VitaminD);
            vm.Amount = "20";
            vm.AddNutrientCommand.Execute(null);
            Assert.AreEqual(1, vm.Nutrients.Count);
            Assert.AreEqual("20 µg", vm.Nutrients[0].AmountText);
            Assert.IsTrue(vm.HasNutrients);
            Assert.AreEqual(-1, vm.SelectedNutrient);
            Assert.AreEqual(string.Empty, vm.UnitText);

            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Give the supplement a name.", vm.Error);

            vm.Name = "Vitamin D3";
            vm.DoseLabel = "tablet";
            await vm.SaveCommand.RunAsync();

            var saved = (await app.Backend.SupplementQueries.GetAll()).Single();
            Assert.AreEqual("Vitamin D3", saved.Name);
            Assert.AreEqual(20m, saved.PerDose.Get(Micronutrient.VitaminD));
            Assert.AreEqual(1, app.Navigation.Pops);
        }

        [TestMethod]
        public async Task Edits_and_deletes_after_confirmation()
        {
            var app = new UiApp();
            var supplement = new Supplement(Guid.NewGuid(), "Iron", "capsule",
                MicronutrientAmounts.From(new Dictionary<Micronutrient, decimal> { [Micronutrient.Iron] = 14 }));
            await app.Backend.Supplements.Add(supplement);
            var vm = app.Get<SupplementEditorViewModel>();

            vm.Edit(supplement);
            Assert.AreEqual("Edit supplement", vm.Title);
            Assert.AreEqual("14 mg", vm.Nutrients.Single().AmountText);

            vm.RemoveNutrientCommand.Execute(vm.Nutrients[0]);
            Assert.IsFalse(vm.HasNutrients);
            vm.Name = "Iron (empty)";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Iron (empty)", (await app.Backend.Supplements.Get(supplement.Id))!.Name);

            vm.Edit((await app.Backend.Supplements.Get(supplement.Id))!);
            app.Dialogs.Confirms.Enqueue(false);
            await vm.DeleteCommand.RunAsync();
            Assert.IsNotNull(await app.Backend.Supplements.Get(supplement.Id));

            app.Dialogs.Confirms.Enqueue(true);
            await vm.DeleteCommand.RunAsync();
            Assert.IsNull(await app.Backend.Supplements.Get(supplement.Id));

            vm.StartNew();
            await vm.DeleteCommand.RunAsync(); // nothing to delete
            Assert.AreEqual(2, app.Navigation.Pops);
        }
    }
}
