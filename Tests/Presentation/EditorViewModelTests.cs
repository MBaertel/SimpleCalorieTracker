using ApplicationLibrary.HealthPlan;
using Tests.Application.HealthPlan;
using ApplicationLibrary.Persistence.Consumables;
using Domain.Foods;
using Domain.Health;
using Domain.Tracking;
using Domain.Types;
using Presentation.ViewModels;

namespace Tests.Presentation
{
    [TestClass]
    public class ConsumableItemFactoryTests : UiTest
    {
        private static Nutrition Per100(decimal kcal, decimal protein = 10, decimal carbs = 20, decimal fat = 5) =>
            new(kcal, protein, carbs, fat, 0, 0, 0);

        private static Food Oats(Serving? serving = null) =>
            new(Guid.NewGuid(), "Oats", "Rolled", "", Per100(370, 13, 60, 7), barcode: null, serving: serving);

        [TestMethod]
        public void Summaries_say_where_a_food_came_from()
        {
            var scanned = ConsumableItemFactory.FromSummary(new ConsumableSummary(Guid.NewGuid(), "Bar", null, "", ConsumableKind.Food, "4001", Per100(450), new Serving("bar", 40)), true);
            Assert.AreEqual("Scanned · bar 40 g", scanned.Subtitle);
            Assert.AreEqual("450", scanned.CaloriesText);
            Assert.AreEqual(40.0, scanned.ProteinShare);
            Assert.AreEqual(45.0, scanned.FatShare);

            var own = ConsumableItemFactory.FromSummary(new ConsumableSummary(Guid.NewGuid(), "Dal", null, "", ConsumableKind.Food, null, Per100(120)), false);
            Assert.AreEqual("Created by you", own.Subtitle);

            var meal = ConsumableItemFactory.FromSummary(new ConsumableSummary(Guid.NewGuid(), "Stew", null, "", ConsumableKind.Meal, null, null), false);
            Assert.AreEqual("Meal", meal.Subtitle);
            Assert.AreEqual("–", meal.CaloriesText);
            Assert.IsTrue(meal.IsMeal);
        }

        [TestMethod]
        public void Online_results_list_their_details()
        {
            var oats = Oats(new Serving("cup", 80));
            oats.PackageGrams = 500;
            var item = ConsumableItemFactory.FromOnline(oats, false);
            Assert.AreEqual("Rolled · cup 80 g · package 500 g", item.Subtitle);
            Assert.AreEqual("370", item.CaloriesText);
            Assert.AreEqual("Food", item.BadgeText);

            var flour = new Food(Guid.NewGuid(), "Wheat flour", "Cereal Grains and Pasta", "", new Nutrition(364, 10, 76, 1, 0, 0, 3), kind: FoodKind.Raw);
            var raw = ConsumableItemFactory.FromOnline(flour, true);
            Assert.AreEqual("Raw", raw.BadgeText);
            Assert.AreEqual("Cereal Grains and Pasta", raw.Subtitle);
        }

        [TestMethod]
        public void Meals_show_per_portion_or_per_100_g()
        {
            var oats = Oats();
            var portioned = new Meal(Guid.NewGuid(), "Porridge", null, "", new[] { new Ingredient(oats, 200) }, portions: 2);
            var item = ConsumableItemFactory.FromMeal(portioned, false);
            Assert.AreEqual("2 portions · 1 ingredient", item.Subtitle);
            Assert.AreEqual("370", item.CaloriesText);
            Assert.AreEqual("kcal/portion", item.CaloriesUnit);

            var cooked = new Meal(Guid.NewGuid(), "Pot", null, "", new[] { new Ingredient(oats, 100), new Ingredient(oats, 100) }, cookedWeightGrams: 500);
            Assert.AreEqual("500 g cooked · 2 ingredients", ConsumableItemFactory.FromMeal(cooked, false).Subtitle);

            var raw = new Meal(Guid.NewGuid(), "Mix", null, "", new[] { new Ingredient(oats, 150) });
            Assert.AreEqual("150 g · 1 ingredient", ConsumableItemFactory.FromMeal(raw, false).Subtitle);
            Assert.AreEqual("kcal/100 g", ConsumableItemFactory.FromMeal(raw, false).CaloriesUnit);

            var empty = new Meal(Guid.NewGuid(), "Nothing yet", null, "");
            Assert.AreEqual("–", ConsumableItemFactory.FromMeal(empty, false).CaloriesText);
        }

        [TestMethod]
        public void Amounts_use_servings_when_they_divide_evenly()
        {
            var slice = new Food(Guid.NewGuid(), "Bread", null, "", Per100(250), serving: new Serving("slice", 40));
            Assert.AreEqual("1 slice", ConsumableItemFactory.AmountText(slice, 40));
            Assert.AreEqual("3 slices", ConsumableItemFactory.AmountText(slice, 120));
            Assert.AreEqual("50 g", ConsumableItemFactory.AmountText(slice, 50));
            Assert.AreEqual("20 g", ConsumableItemFactory.AmountText(slice, 20));

            var labelled = new Food(Guid.NewGuid(), "Yogurt", null, "", Per100(60), serving: new Serving("pot 150 g", 150));
            Assert.AreEqual("2 pot 150 g", ConsumableItemFactory.AmountText(labelled, 300));

            var meal = new Meal(Guid.NewGuid(), "Porridge", null, "", new[] { new Ingredient(Oats(), 200) }, portions: 2);
            Assert.AreEqual("2 portions", ConsumableItemFactory.AmountText(meal, 200));
            Assert.AreEqual("75 g", ConsumableItemFactory.AmountText(Oats(), 75));
        }
    }

    [TestClass]
    public class PlanTextTests : UiTest
    {
        [TestMethod]
        public void Details_describe_sets_time_and_calories()
        {
            var squat = new PlannedExercise(Guid.NewGuid(), "Squat", new[] { DayOfWeek.Monday }) { Sets = 3, Reps = 10, WeightKg = 60 };
            Assert.AreEqual("3 × 10 @ 60 kg", PlanText.Detail(squat));
            squat.WeightKg = null;
            squat.DurationMinutes = 9;
            squat.EstimatedCalories = 50;
            Assert.AreEqual("3 × 10 · 9 min · 50 kcal", PlanText.Detail(squat));
            Assert.AreEqual("4 sets", PlanText.Detail(new PlannedExercise(Guid.NewGuid(), "Plank", new[] { DayOfWeek.Monday }) { Sets = 4 }));
            Assert.AreEqual("No details", PlanText.Detail(new PlannedExercise(Guid.NewGuid(), "Walk", new[] { DayOfWeek.Monday }) { EstimatedCalories = 0 }));
        }

        [TestMethod]
        public void Days_follow_the_culture_week()
        {
            var all = new PlannedExercise(Guid.NewGuid(), "Walk", Enum.GetValues<DayOfWeek>());
            Assert.AreEqual("Every day", PlanText.Days(all));
            // en-US weeks start on Sunday.
            Assert.AreEqual("Sun, Mon, Fri", PlanText.Days(new PlannedExercise(Guid.NewGuid(), "Run", new[] { DayOfWeek.Friday, DayOfWeek.Monday, DayOfWeek.Sunday })));
        }

        [TestMethod]
        public void Progression_is_described_per_kind()
        {
            var start = UiApp.DefaultNow.Date;
            var strength = new PlannedExercise(Guid.NewGuid(), "Squat", new[] { DayOfWeek.Monday })
            {
                Sets = 3, Reps = 10, Progression = new Progression(start, 1, 0, 14, 4, null),
            };
            Assert.AreEqual("Gets harder: +1 rep a week, up to 4 × 14", PlanText.Progression(strength));

            strength.Progression = new Progression(start, 0.5m, 0, 14, null, null);
            Assert.AreEqual("Gets harder: +1 rep every 2 weeks, up to 3 × 14", PlanText.Progression(strength));

            strength.Progression = new Progression(start, 2, 0, 14, 4, null);
            strength.WeightKg = 60;
            Assert.AreEqual("Gets harder: +2 reps a week up to 14, then more weight", PlanText.Progression(strength));

            var run = new PlannedExercise(Guid.NewGuid(), "Run", new[] { DayOfWeek.Friday }) { DurationMinutes = 30, Progression = new Progression(start, 0, 10, null, null, 45) };
            Assert.AreEqual("Gets longer: +10 % a week, up to 45 min", PlanText.Progression(run));
            run.Progression = new Progression(start, 0, 10, null, null, null);
            Assert.AreEqual("Gets longer: +10 % a week", PlanText.Progression(run));

            run.Progression = new Progression(start, 0, 0, null, null, null);
            Assert.AreEqual(string.Empty, PlanText.Progression(run));
            run.Progression = null;
            Assert.AreEqual(string.Empty, PlanText.Progression(run));
        }
    }

    [TestClass]
    public class PlannedExerciseEditorViewModelTests : UiTest
    {
        [TestMethod]
        public async Task Plans_a_cardio_session_after_validation()
        {
            var app = new UiApp();
            var vm = app.Get<PlannedExerciseEditorViewModel>();
            vm.StartNew();
            Assert.AreEqual("Plan exercise", vm.Title);
            Assert.IsTrue(vm.IsCardio);
            Assert.AreEqual(7, vm.Days.Count);
            Assert.AreEqual(DayOfWeek.Sunday, vm.Days[0].Day); // en-US
            Assert.AreEqual("Sun", vm.Days[0].Label);

            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Give the exercise a name.", vm.Error);
            vm.Name = "Run";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Pick at least one day.", vm.Error);

            vm.ToggleDayCommand.Execute(vm.Days[1]);
            vm.ToggleDayCommand.Execute(vm.Days[3]);
            vm.Minutes = "abc";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Minutes and calories must be positive numbers.", vm.Error);

            vm.Minutes = "30";
            vm.Calories = "300";
            await vm.SaveCommand.RunAsync();

            var saved = (await app.Backend.Plan.GetPlanAsync()).Single();
            CollectionAssert.AreEquivalent(new[] { DayOfWeek.Monday, DayOfWeek.Wednesday }, saved.Days.ToList());
            Assert.AreEqual(30, saved.DurationMinutes);
            Assert.IsFalse(saved.IsGenerated);
            Assert.AreEqual(1, app.Navigation.Pops);
        }

        [TestMethod]
        public async Task Editing_keeps_the_library_link_and_progression()
        {
            var app = new UiApp();
            var progression = new Progression(app.Today,1, 0, 14, 4, null);
            var squat = new PlannedExercise(Guid.NewGuid(), "Squat", new[] { DayOfWeek.Monday })
            {
                Sets = 3, Reps = 10, WeightKg = 60, ExerciseId = BuiltInExercises.Squat, IsGenerated = true, Progression = progression,
            };
            await app.Backend.Plan.SaveAsync(squat);
            var vm = app.Get<PlannedExerciseEditorViewModel>();

            vm.Edit(squat);
            Assert.AreEqual("Edit exercise", vm.Title);
            Assert.IsTrue(vm.IsStrength);
            Assert.AreEqual("60", vm.Weight);
            Assert.IsTrue(vm.Days.Single(x => x.Day == DayOfWeek.Monday).IsSelected);

            vm.Reps = "0";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Sets, reps, weight and calories must be positive numbers.", vm.Error);

            vm.Reps = "12";
            await vm.SaveCommand.RunAsync();
            var saved = (await app.Backend.Plan.GetPlanAsync()).Single();
            Assert.AreEqual(12, saved.Reps);
            Assert.AreEqual(BuiltInExercises.Squat, saved.ExerciseId);
            Assert.AreEqual(progression, saved.Progression);
            Assert.IsFalse(saved.IsGenerated); // edited by hand: a plan rebuild keeps it

            vm.Edit(saved);
            app.Dialogs.Confirms.Enqueue(false);
            await vm.DeleteCommand.RunAsync();
            Assert.AreEqual(1, (await app.Backend.Plan.GetPlanAsync()).Count);
            app.Dialogs.Confirms.Enqueue(true);
            await vm.DeleteCommand.RunAsync();
            Assert.AreEqual(0, (await app.Backend.Plan.GetPlanAsync()).Count);

            vm.StartNew();
            await vm.DeleteCommand.RunAsync();
            Assert.AreEqual(2, app.Navigation.Pops);
        }
    }

    [TestClass]
    public class ExerciseEditorViewModelTests : UiTest
    {
        [TestMethod]
        public async Task Adds_a_custom_exercise_as_a_favourite()
        {
            var app = new UiApp();
            var vm = app.Get<ExerciseEditorViewModel>();
            vm.StartNew(ExerciseCategory.Cardio);
            Assert.AreEqual(1, vm.Category); // UI order: Strength, Cardio, Mobility
            Assert.AreEqual("7", vm.MetPlaceholder);

            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Give the exercise a name.", vm.Error);
            vm.Name = "Bouldering";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Pick at least one body area.", vm.Error);

            vm.ToggleChipCommand.Execute(vm.MuscleChips.Single(x => x.Label == "Arms"));
            vm.ToggleChipCommand.Execute(vm.MuscleChips.Single(x => x.Label == "Back"));
            vm.ToggleChipCommand.Execute(vm.EquipmentChips.Single(x => x.Label == "Pull-up bar"));
            vm.ToggleChipCommand.Execute(vm.StressChips.Single(x => x.Label == "Wrists"));
            vm.Met = "-1";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Intensity (MET) must be a positive number.", vm.Error);
            Assert.IsTrue(vm.HasError);

            vm.Met = "";
            vm.Category = 0;
            Assert.AreEqual("5", vm.MetPlaceholder);
            await vm.SaveCommand.RunAsync();

            var saved = (await app.Backend.Library.SearchAsync(text: "Bouldering")).Single();
            Assert.AreEqual(ExerciseCategory.Strength, saved.Category);
            Assert.AreEqual(MuscleGroups.Arms | MuscleGroups.Back, saved.MuscleGroups);
            Assert.AreEqual(Equipment.PullUpBar, saved.Equipment);
            Assert.AreEqual(Limitations.Wrists, saved.Stresses);
            Assert.AreEqual(5m, saved.Met);
            Assert.AreEqual(3, saved.DefaultSets);
            Assert.IsTrue(saved.IsFavourite);
            Assert.AreEqual(1, app.Navigation.Pops);

            vm.StartNew(ExerciseCategory.Mobility);
            Assert.IsFalse(vm.MuscleChips.Any(x => x.IsSelected));
            vm.Name = "Yoga flow";
            vm.ToggleChipCommand.Execute(vm.MuscleChips.Single(x => x.Label == "Full body"));
            vm.Met = "3";
            await vm.SaveCommand.RunAsync();
            var yoga = (await app.Backend.Library.SearchAsync(text: "Yoga flow")).Single();
            Assert.AreEqual(30, yoga.DefaultMinutes);
            Assert.AreEqual(3m, yoga.Met);
            Assert.IsFalse(ExercisePlanGenerator.IsStretch(yoga));
        }

        [TestMethod]
        public async Task Own_stretches_and_posture_exercises_are_used_by_plans()
        {
            var app = new UiApp();
            var vm = app.Get<ExerciseEditorViewModel>();
            vm.StartNew(ExerciseCategory.Mobility);
            Assert.IsTrue(vm.IsMobility);
            Assert.IsTrue(vm.CanBePosture);
            Assert.AreEqual("Works (optional)", vm.WorksLabel);
            vm.Name = "Couch stretch";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Pick at least one area it stretches or works.", vm.Error);

            vm.MobilityKind = 0;
            StringAssert.StartsWith(vm.MobilityHint, "5 min");
            vm.ToggleChipCommand.Execute(vm.StretchChips.Single(x => x.Label == "Hips"));
            await vm.SaveCommand.RunAsync();
            var stretch = (await app.Backend.Library.SearchAsync(text: "Couch stretch")).Single();
            Assert.AreEqual(MobilityAreas.Hips, stretch.Stretches);
            Assert.AreEqual(ExercisePlanGenerator.StretchMinutes, stretch.DefaultMinutes);
            Assert.IsTrue(ExercisePlanGenerator.IsStretch(stretch));

            vm.StartNew(ExerciseCategory.Cardio);
            Assert.IsFalse(vm.CanBePosture);
            Assert.IsFalse(vm.IsMobility);
            vm.Category = 0;
            Assert.IsTrue(vm.CanBePosture);
            vm.Name = "Band pull-apart";
            vm.IsPosture = true;
            vm.ToggleChipCommand.Execute(vm.MuscleChips.Single(x => x.Label == "Back"));
            await vm.SaveCommand.RunAsync();
            var posture = (await app.Backend.Library.SearchAsync(text: "Band pull-apart")).Single();
            Assert.IsTrue(posture.IsPosture);
            Assert.AreEqual(MobilityAreas.None, posture.Stretches);

            // Favourites come first: a plan for posture and hip mobility picks both.
            await app.Backend.Tracking.AddWeightEntry(70);
            var profile = PlanProfiles.Female();
            profile.TrainingGoals = TrainingGoals.MuscleMass | TrainingGoals.Posture | TrainingGoals.Flexibility;
            profile.FlexibilityAreas = MobilityAreas.Hips;
            var plan = await app.Backend.HealthPlan.PreviewAsync(profile);
            var names = plan.Sessions.Select(x => x.Name).ToList();
            CollectionAssert.Contains(names, "Band pull-apart");
            CollectionAssert.Contains(names, "Couch stretch");
        }
    }
}
