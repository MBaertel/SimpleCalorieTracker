using Domain.Foods;
using Domain.Tracking;
using Domain.Types;
using Microsoft.Extensions.DependencyInjection;
using ApplicationLibrary.Foods;
using Presentation.Navigation;
using Presentation.Services;
using Presentation.ViewModels;

namespace Tests.Presentation
{
    internal static class Foods
    {
        public static Food Oats(string? barcode = null, Serving? serving = null) =>
            new(Guid.NewGuid(), "Oats", null, "", new Nutrition(370, 13, 60, 7, 1, 0, 10), barcode, serving);

        /// <summary>A raw ingredient as USDA has it: 81 g a cup (density 0.342 g/ml), no barcode.</summary>
        public static Food RawOats() =>
            new(Guid.NewGuid(), "Oats, rolled", "Cereal Grains and Pasta", "", new Nutrition(379, 13.2m, 67.7m, 6.5m, 1, 0.02m, 10.1m), kind: FoodKind.Raw)
            {
                SourceId = "usda:173904",
            };

        public static async Task<IReadOnlyList<IntakeEntry>> Intake(UiApp app) =>
            (await app.Backend.Tracking.GetTimeSeriesEntries(app.Today)).OfType<IntakeEntry>().ToList();
    }

    [TestClass]
    public class FoodEditorViewModelTests : UiTest
    {
        [TestMethod]
        public async Task Validates_the_label_and_runs_the_callback_after_saving()
        {
            var app = new UiApp();
            var vm = app.Get<FoodEditorViewModel>();
            Food? created = null;
            vm.StartNew("4001", food => { created = food; return Task.CompletedTask; });
            Assert.AreEqual("Create food", vm.Title);
            Assert.AreEqual("4001", vm.Barcode);
            Assert.IsFalse(vm.DeleteCommand.CanExecute(null));
            Assert.AreEqual(string.Empty, vm.MicronutrientNote);

            async Task Expect(string error) { await vm.SaveCommand.RunAsync(); Assert.AreEqual(error, vm.Error); Assert.IsTrue(vm.HasError); }
            await Expect("Give the food a name.");
            vm.Name = "Granola";
            await Expect("Enter the calories per 100 g.");
            vm.Calories = "450";
            vm.Protein = "x";
            await Expect("Nutrition values must be numbers of 0 or more.");
            vm.Protein = "50";
            vm.Carbs = "60";
            await Expect("Macros add up to more than 100 g per 100 g.");
            vm.Carbs = "30";
            vm.Fat = "12";
            vm.ServingGrams = "0";
            await Expect("The serving must weigh more than 0 g.");
            vm.ServingGrams = "45";
            vm.Description = "  Crunchy ";

            await vm.SaveCommand.RunAsync();

            Assert.IsNull(vm.Error);
            Assert.IsNotNull(created);
            Assert.AreEqual("serving", created!.Serving!.Label);
            Assert.AreEqual("Crunchy", created.Description);
            var saved = (Food)(await app.Backend.Consumables.Get(created.Id))!;
            Assert.AreEqual(450m, saved.NutritionPer100g.Calories);
            Assert.AreEqual("4001", saved.Barcode);
            Assert.AreEqual(1, app.Navigation.Pops);
        }

        [TestMethod]
        public async Task Editing_keeps_micronutrients_and_deleting_needs_confirmation()
        {
            var app = new UiApp();
            var micros = MicronutrientAmounts.From(new Dictionary<Micronutrient, decimal> { [Micronutrient.Iron] = 4 });
            var food = new Food(Guid.NewGuid(), "Lentils", "Red", "img", new Nutrition(350, 24, 50, 1, 2, 0, 11, micros), serving: new Serving("cup", 190));
            await app.Backend.Consumables.Add(food);
            var vm = app.Get<FoodEditorViewModel>();

            vm.Edit(food);
            Assert.AreEqual("Edit food", vm.Title);
            Assert.IsTrue(vm.IsExisting);
            Assert.AreEqual("cup", vm.ServingLabel);
            Assert.AreEqual("190", vm.ServingGrams);
            Assert.AreEqual("Also has data for 1 micronutrient, kept as is.", vm.MicronutrientNote);
            Assert.IsTrue(vm.DeleteCommand.CanExecute(null));

            vm.Calories = "340";
            await vm.SaveCommand.RunAsync();
            var saved = (Food)(await app.Backend.Consumables.Get(food.Id))!;
            Assert.AreEqual(340m, saved.NutritionPer100g.Calories);
            Assert.AreEqual(4m, saved.NutritionPer100g.Micronutrients.Get(Micronutrient.Iron));

            // An ingredient of a meal can't be deleted.
            await app.Backend.Consumables.Add(new Meal(Guid.NewGuid(), "Dal", null, "", new[] { new Ingredient(saved, 200) }));
            app.Dialogs.Confirms.Enqueue(true);
            await vm.DeleteCommand.RunAsync();
            Assert.AreEqual("Can't delete", app.Dialogs.Alerts.Single().Title);
            Assert.IsNotNull(await app.Backend.Consumables.Get(food.Id));

            var plain = Foods.Oats();
            await app.Backend.Consumables.Add(plain);
            vm.Edit(plain);
            await vm.DeleteCommand.RunAsync(); // cancelled
            Assert.IsNotNull(await app.Backend.Consumables.Get(plain.Id));
            app.Dialogs.Confirms.Enqueue(true);
            await vm.DeleteCommand.RunAsync();
            Assert.IsNull(await app.Backend.Consumables.Get(plain.Id));
            Assert.AreEqual(2, app.Navigation.Pops);
        }
    }

    [TestClass]
    public class FoodActionsTests : UiTest
    {
        [TestMethod]
        public async Task Scanning_a_saved_or_online_product_logs_it()
        {
            var app = new UiApp();
            var actions = app.Get<FoodActions>();
            await app.Backend.Consumables.Add(Foods.Oats("111"));
            app.Backend.Online.Products["222"] = new Food(Guid.NewGuid(), "Cola", null, "", new Nutrition(42, 0, 10.6m, 0, 10.6m, 0, 0), "222");

            var logged = 0;
            Task Logged() { logged++; return Task.CompletedTask; }

            await actions.ScanAndLogAsync(Logged); // cancelled scan
            Assert.AreEqual(0, app.Navigation.Stack.Count);

            app.Scanner.Codes.Enqueue("111");
            await actions.ScanAndLogAsync(Logged);
            await app.EnterAmountAsync("50");

            app.Scanner.Codes.Enqueue("222");
            await actions.ScanAndLogAsync(Logged);
            await app.EnterAmountAsync("330");

            app.Scanner.Codes.Enqueue("222");
            await actions.ScanAndLogAsync(Logged);
            await app.CancelAmountAsync();

            Assert.AreEqual(2, logged);
            Assert.AreEqual(0, app.Navigation.Stack.Count);

            var intake = await Foods.Intake(app);
            Assert.AreEqual(2, intake.Count);
            CollectionAssert.AreEquivalent(new[] { 50m, 330m }, intake.Select(x => x.AmountGrams!.Value).ToList());
        }

        [TestMethod]
        public async Task A_scanned_product_is_confirmed_with_its_name_and_picture_before_it_is_added()
        {
            var app = new UiApp();
            var actions = app.Get<FoodActions>();
            app.Backend.Online.Products["222"] = new Food(Guid.NewGuid(), "Cola", "Fritz", "https://images.example/cola.jpg",
                new Nutrition(42, 0, 10.6m, 0, 10.6m, 0, 0), "222", new Serving("bottle", 330));

            app.Scanner.Codes.Enqueue("222");
            await actions.ScanAndLogAsync();
            var popup = app.AmountPage;
            Assert.AreEqual("Cola", popup.Title);
            Assert.AreEqual("Fritz", popup.Description);
            Assert.AreEqual("https://images.example/cola.jpg", popup.ImageUri);
            Assert.IsTrue(popup.HasImage);
            Assert.AreEqual("Add", popup.AcceptText);
            Assert.AreEqual("bottle", popup.SelectedUnit!.Name);
            Assert.AreEqual("1", popup.Quantity);
            StringAssert.StartsWith(popup.PreviewText, "330 g · 139 kcal");

            // Closed without adding: nothing is logged, and the product isn't added to "My foods".
            await app.CancelAmountAsync();
            Assert.AreEqual(0, (await Foods.Intake(app)).Count);
            Assert.AreEqual(0, (await app.Backend.ConsumableQueries.Search("")).Count);

            // The second scan finds it on the device; the amount entered is what's logged.
            app.Scanner.Codes.Enqueue("222");
            await actions.ScanAndLogAsync();
            await app.EnterAmountAsync("0.5", "bottle");

            Assert.AreEqual(1, app.Backend.Online.BarcodeLookups);
            Assert.AreEqual(165m, (await Foods.Intake(app)).Single().AmountGrams);
            Assert.AreEqual("Cola", (await app.Backend.ConsumableQueries.Search("")).Single().Name);
            Assert.AreEqual(0, app.Navigation.Stack.Count);
        }

        [TestMethod]
        public async Task A_product_without_a_picture_shows_none()
        {
            var app = new UiApp();
            await app.Backend.Consumables.Add(Foods.Oats("111"));
            app.Scanner.Codes.Enqueue("111");
            await app.Get<FoodActions>().ScanAndLogAsync();

            Assert.IsFalse(app.AmountPage.HasImage);
            Assert.IsFalse(app.AmountPage.HasDescription);
        }

        [TestMethod]
        public async Task An_unknown_barcode_offers_to_create_the_food_then_logs_it()
        {
            var app = new UiApp();
            var actions = app.Get<FoodActions>();

            app.Scanner.Codes.Enqueue("999");
            await actions.ScanAndLogAsync(); // declined
            Assert.AreEqual(0, app.Navigation.Stack.Count);

            app.Scanner.Codes.Enqueue("999");
            app.Dialogs.Confirms.Enqueue(true);
            await actions.ScanAndLogAsync();
            var editor = app.Navigation.Pushed<FoodEditorViewModel>();
            Assert.AreEqual("999", editor.Barcode);

            editor.Name = "Mystery bar";
            editor.Calories = "400";
            await editor.SaveCommand.RunAsync();
            await app.EnterAmountAsync("40");

            Assert.AreEqual(40m, (await Foods.Intake(app)).Single().AmountGrams);
        }

        [TestMethod]
        public async Task Scanning_into_the_library_saves_without_logging()
        {
            var app = new UiApp();
            var actions = app.Get<FoodActions>();
            app.Backend.Online.Products["222"] = new Food(Guid.NewGuid(), "Cola", null, "", new Nutrition(42, 0, 10.6m, 0, 10.6m, 0, 0), "222");
            var added = 0;

            await actions.ScanIntoLibraryAsync(); // cancelled
            app.Scanner.Codes.Enqueue("222");
            await actions.ScanIntoLibraryAsync(() => { added++; return Task.CompletedTask; });
            Assert.AreEqual(("Cola", "Saved to your foods."), app.Dialogs.Alerts.Single());
            app.Scanner.Codes.Enqueue("222");
            await actions.ScanIntoLibraryAsync();

            app.Scanner.Codes.Enqueue("999");
            app.Dialogs.Confirms.Enqueue(true);
            await actions.ScanIntoLibraryAsync(() => { added++; return Task.CompletedTask; });
            var editor = app.Navigation.Pushed<FoodEditorViewModel>();
            editor.Name = "New";
            editor.Calories = "100";
            await editor.SaveCommand.RunAsync();

            app.Scanner.Codes.Enqueue("998");
            app.Dialogs.Confirms.Enqueue(true);
            await actions.ScanIntoLibraryAsync();
            editor = app.Navigation.Pushed<FoodEditorViewModel>();
            editor.Name = "Newer";
            editor.Calories = "100";
            await editor.SaveCommand.RunAsync();

            Assert.AreEqual(2, added);
            Assert.AreEqual(0, (await Foods.Intake(app)).Count);
            Assert.AreEqual(3, (await app.Backend.ConsumableQueries.Search("")).Count);
        }

        [TestMethod]
        public async Task Scanning_an_ingredient_asks_how_much()
        {
            var app = new UiApp();
            var actions = app.Get<FoodActions>();
            await app.Backend.Consumables.Add(Foods.Oats("111"));
            var picked = new List<DraftIngredient>();
            Task Pick(DraftIngredient x) { picked.Add(x); return Task.CompletedTask; }

            await actions.ScanIngredientAsync(Pick);
            app.Scanner.Codes.Enqueue("999");
            await actions.ScanIngredientAsync(Pick);
            Assert.AreEqual("Not found", app.Dialogs.Alerts.Single().Title);

            app.Scanner.Codes.Enqueue("111");
            await actions.ScanIngredientAsync(Pick);
            Assert.AreEqual("Add to meal", app.AmountPage.AcceptText);
            await app.CancelAmountAsync();
            app.Scanner.Codes.Enqueue("111");
            await actions.ScanIngredientAsync(Pick);
            await app.EnterAmountAsync("80");

            var ingredient = picked.Single();
            Assert.AreEqual("Oats", ingredient.Consumable.Name);
            Assert.AreEqual(80m, ingredient.Grams);
            Assert.AreEqual("80 g", ingredient.AmountText);
        }

        [TestMethod]
        public async Task A_failed_lookup_explains_itself()
        {
            var app = new UiApp(configure: s => s.AddSingleton<IFoodLookupService, UnreachableLookup>());
            app.Scanner.Codes.Enqueue("111");
            app.Dialogs.Confirms.Enqueue(false);

            await app.Get<FoodActions>().ScanAndLogAsync();
            Assert.AreEqual(0, app.Navigation.Stack.Count);

            Assert.AreEqual("Lookup failed", app.Dialogs.Alerts.Single().Title);
            StringAssert.Contains(app.Dialogs.Alerts[0].Message, "Fake DB");
        }

        [TestMethod]
        public async Task Manual_barcode_entry_keeps_only_digits()
        {
            var dialogs = new FakeDialogs();
            var scanner = new ManualBarcodeEntry(dialogs);
            dialogs.Texts.Enqueue("40 01-23");
            dialogs.Texts.Enqueue("abc");

            Assert.AreEqual("400123", await scanner.ScanAsync());
            Assert.AreEqual(InputKind.Numeric, dialogs.LastInputKind);
            Assert.IsNull(await scanner.ScanAsync());
            Assert.IsNull(await scanner.ScanAsync()); // cancelled
        }
    }

    [TestClass]
    public class MainAndAddSheetTests : UiTest
    {
        [TestMethod]
        public void Main_switches_tabs_and_closes_the_sheet()
        {
            var main = new MainViewModel();
            Assert.AreEqual(AppTab.Home, main.SelectedTab);
            main.ToggleAddSheetCommand.Execute(null);
            Assert.IsTrue(main.IsAddSheetOpen);
            main.SelectTabCommand.Execute(AppTab.Food);
            Assert.AreEqual(AppTab.Food, main.SelectedTab);
            Assert.IsFalse(main.IsAddSheetOpen);
            main.OpenAddSheet();
            main.CloseAddSheetCommand.Execute(null);
            Assert.IsFalse(main.IsAddSheetOpen);
        }

        [TestMethod]
        public async Task Sheet_actions_log_and_close()
        {
            var app = new UiApp();
            var main = app.Get<MainViewModel>();
            var sheet = app.Get<AddSheetViewModel>();

            main.OpenAddSheet();
            await sheet.QuickKcalCommand.RunAsync(); // cancelled
            Assert.IsTrue(main.IsAddSheetOpen);
            app.Dialogs.Numbers.Enqueue(250);
            await sheet.QuickKcalCommand.RunAsync();
            Assert.IsFalse(main.IsAddSheetOpen);
            Assert.AreEqual(250m, (await Foods.Intake(app)).Single().CaloriesConsumed);

            main.OpenAddSheet();
            await sheet.WeightCommand.RunAsync(); // cancelled
            app.Dialogs.Numbers.Enqueue(900);
            await sheet.WeightCommand.RunAsync();
            Assert.AreEqual("That doesn't look like a weight in kg.", app.Dialogs.Alerts.Single().Message);
            Assert.IsTrue(main.IsAddSheetOpen);
            app.Dialogs.Numbers.Enqueue(81.5m);
            await sheet.WeightCommand.RunAsync();
            Assert.IsFalse(main.IsAddSheetOpen);
            Assert.AreEqual(81.5m, (await app.Backend.Tracking.GetTimeSeriesEntries(app.Today)).OfType<WeightEntry>().Single().WeightKg);

            await sheet.SearchFoodCommand.RunAsync();
            await sheet.CustomMealCommand.RunAsync();
            await sheet.ExerciseCommand.RunAsync();
            await sheet.ScanBarcodeCommand.RunAsync(); // scan cancelled
            CollectionAssert.AreEqual(
                new[] { typeof(FoodSearchViewModel), typeof(MealEditorViewModel), typeof(LogExerciseViewModel) },
                app.Navigation.Stack.Select(x => x.GetType()).ToList());
        }

        [TestMethod]
        public async Task Recent_foods_can_be_added_again()
        {
            var app = new UiApp();
            var sheet = app.Get<AddSheetViewModel>();
            var oats = Foods.Oats(serving: new Serving("cup", 80));
            await app.Backend.Consumables.Add(oats);
            var gone = Foods.Oats();
            await app.Backend.Consumables.Add(gone);
            await app.Backend.Tracking.AddIntakeEntry(oats, 160, day: app.Today.AddDays(-1));
            await app.Backend.Tracking.AddIntakeEntry(gone, 50, day: app.Today.AddDays(-1));
            await app.Backend.Tracking.AddIntakeEntry(300); // no consumable: not a recent item
            await app.Backend.Consumables.Delete(gone.Id);

            await sheet.ActivateAsync();

            Assert.IsTrue(sheet.HasRecent);
            var recent = sheet.Recent.Single();
            Assert.AreEqual("2 cups · 592 kcal", recent.Subtitle);

            await sheet.AddRecentCommand.RunAsync(recent);
            await sheet.AddRecentCommand.RunAsync(new RecentItem(Guid.NewGuid(), "Gone", false, 10, ""));
            Assert.AreEqual(160m, (await Foods.Intake(app)).Single(x => x.ConsumableId == oats.Id).AmountGrams);
        }
    }
}
