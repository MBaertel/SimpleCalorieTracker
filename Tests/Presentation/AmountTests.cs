using ApplicationLibrary.Foods;
using Domain.Foods;
using Domain.Types;
using Microsoft.Extensions.DependencyInjection;
using Presentation.Services;
using Presentation.Utils;
using Presentation.ViewModels;
using static Tests.Presentation.CommandExtensions;

namespace Tests.Presentation
{
    [TestClass]
    public class AmountTests : UiTest
    {
        private static Food Milk() =>
            new(Guid.NewGuid(), "Milk", "Dairy", "", new Nutrition(64, 3.4m, 4.8m, 3.6m, 4.8m, 0.1m, 0), "4001", new Serving("glass", 200))
            {
                PackageGrams = 1000,
                DensityGramsPerMl = 1.03m,
            };

        private static async Task<AmountViewModel> Open(UiApp app, Consumable consumable, Amount? initial = null)
        {
            await app.Get<FoodActions>().ChooseAmountAsync(consumable, "Add", (_, _) => Task.CompletedTask, initial);
            return app.AmountPage;
        }

        [TestMethod]
        public void Quantities_can_be_written_as_in_recipes()
        {
            Assert.AreEqual(2m, Parse.Quantity("2"));
            Assert.AreEqual(1.5m, Parse.Quantity(" 1.5 "));
            Assert.AreEqual(1.5m, Parse.Quantity("1,5"));
            Assert.AreEqual(0.5m, Parse.Quantity("1/2"));
            Assert.AreEqual(1.75m, Parse.Quantity("1 3/4"));
            Assert.AreEqual(0.5m, Parse.Quantity("½"));
            Assert.AreEqual(2.25m, Parse.Quantity("2¼"));
            Assert.AreEqual(2m / 3, Parse.Quantity("⅔"));
            foreach (var bad in new[] { "", "0", "-1", "1/0", "a/2", "1 2 3/4", "x½", "0/2", "cup" })
                Assert.IsNull(Parse.Quantity(bad), bad);
        }

        [TestMethod]
        public async Task The_page_starts_from_a_serving_and_converts_between_weights()
        {
            var app = new UiApp();
            var vm = await Open(app, Milk());

            Assert.AreEqual("Milk", vm.Title);
            Assert.AreEqual("Packaged food", vm.Subtitle);
            Assert.AreEqual("Add", vm.AcceptText);
            CollectionAssert.AreEqual(new[] { "glass", "package" }, vm.Portions.Select(x => x.Name).ToArray());
            CollectionAssert.AreEqual(new[] { "g", "kg", "oz", "lb", "ml", "l", "tsp", "tbsp", "fl oz", "cup" }, vm.Units.Select(x => x.Name).ToArray());
            Assert.AreEqual("glass · 200 g", vm.Portions[0].Label);
            Assert.AreEqual("g", vm.Units[0].Label);
            Assert.IsFalse(vm.HasVolumeHint);

            Assert.AreEqual("glass", vm.SelectedUnit!.Name);
            Assert.AreEqual("1", vm.Quantity);
            Assert.AreEqual("glass", vm.UnitText);
            Assert.AreEqual("200 g · 128 kcal · 6.8 g protein · 9.6 g carbs · 7.2 g fat", vm.PreviewText);

            vm.Quantity = "2";
            Assert.AreEqual("glasses", vm.UnitText);
            vm.SelectUnitCommand.Execute(vm.Units.Single(x => x.Name == "g"));
            Assert.AreEqual("400", vm.Quantity); // weights convert what's there
            Assert.AreEqual("256 kcal · 13.6 g protein · 19.2 g carbs · 14.4 g fat", vm.PreviewText);
            vm.SelectUnitCommand.Execute(vm.Units.Single(x => x.Name == "oz"));
            Assert.AreEqual("14.1", vm.Quantity);
            vm.SelectUnitCommand.Execute(vm.Units.Single(x => x.Name == "oz")); // already selected
            vm.SelectUnitCommand.Execute(vm.Units.Single(x => x.Name == "cup"));
            Assert.AreEqual("1", vm.Quantity); // other units start from one
            Assert.AreEqual(1, vm.Portions.Concat(vm.Units).Count(x => x.IsSelected));

            vm.Quantity = "half";
            Assert.AreEqual("Enter an amount, e.g. 1, 0.5 or 1/2.", vm.PreviewText);
            await vm.AcceptCommand.RunAsync();
            Assert.IsTrue(vm.HasError);
            vm.Quantity = "1/2";
            Assert.IsFalse(vm.HasError);
            vm.SelectUnitCommand.Execute(vm.Units.Single(x => x.Name == "kg"));
            vm.Quantity = "101";
            await vm.AcceptCommand.RunAsync();
            Assert.AreEqual("That's more than 100 kg.", vm.Error);
            Assert.AreEqual(1, app.Navigation.Stack.Count);
        }

        [TestMethod]
        public async Task Without_a_density_there_are_no_volumes_and_the_page_says_why()
        {
            var app = new UiApp();
            var flour = new Food(Guid.NewGuid(), "Flour", null, "", new Nutrition(364, 10, 76, 1, 0, 0, 3), kind: FoodKind.Raw);
            var vm = await Open(app, flour);
            Assert.AreEqual("Raw ingredient", vm.Subtitle);
            Assert.IsFalse(vm.HasPortions);
            Assert.AreEqual("g", vm.SelectedUnit!.Name);
            Assert.AreEqual("100", vm.Quantity);
            Assert.IsTrue(vm.HasVolumeHint);
            StringAssert.Contains(vm.VolumeHint, "what a cup weighs");
            Assert.IsFalse(vm.Units.Any(x => x.Measure.Kind == MeasureKind.Volume));

            await app.CancelAmountAsync();
            var packaged = new Food(Guid.NewGuid(), "Crisps", null, "", new Nutrition(536, 6, 53, 34, 1, 1.3m, 4));
            StringAssert.StartsWith((await Open(app, packaged)).VolumeHint, "To measure by cups");
        }

        [TestMethod]
        public async Task Meals_start_from_a_portion_and_an_initial_amount_is_kept()
        {
            var app = new UiApp();
            var oats = Foods.Oats();
            var meal = new Meal(Guid.NewGuid(), "Porridge", null, "", new[] { new Ingredient(oats, 300) }, portions: 3);
            var vm = await Open(app, meal);
            Assert.AreEqual("Meal", vm.Subtitle);
            CollectionAssert.AreEqual(new[] { "portion", "whole recipe" }, vm.Portions.Select(x => x.Name).ToArray());
            Assert.AreEqual("portion", vm.SelectedUnit!.Name);
            Assert.AreEqual("100 g · 370 kcal · 13 g protein · 60 g carbs · 7 g fat", vm.PreviewText);
            await app.CancelAmountAsync();

            var milk = Milk();
            vm = await Open(app, milk, new Amount(1m / 3, "package"));
            Assert.AreEqual("package", vm.SelectedUnit!.Name);
            Assert.AreEqual("1/3", vm.Quantity);
            await app.CancelAmountAsync();
            vm = await Open(app, milk, new Amount(1.5m + 2m / 3 - 0.5m, "cup")); // 1⅔
            Assert.AreEqual("1 2/3", vm.Quantity);
            await app.CancelAmountAsync();
            vm = await Open(app, milk, new Amount(2, "pinch")); // a unit the food doesn't have
            Assert.AreEqual("glass", vm.SelectedUnit!.Name);
        }

        [TestMethod]
        public async Task A_meal_can_be_built_from_cups_spoons_and_part_of_a_package()
        {
            var app = new UiApp();
            app.Backend.RawOnline.Products["oats"] = Foods.RawOats();
            app.Backend.RawOnline.Details["usda:173904"] = new List<Serving> { new("cup", 81) };
            var milk = Milk();
            await app.Backend.Consumables.Add(milk);

            var editor = app.Get<MealEditorViewModel>();
            editor.StartNew();
            editor.Name = "Porridge";

            // Rolled oats from the raw-ingredient source, in cups.
            await editor.AddIngredientCommand.RunAsync();
            var search = app.Navigation.Pushed<FoodSearchViewModel>();
            await search.ActivateAsync();
            search.Query = "oats";
            var raw = search.Section(SearchGroup.Ingredients);
            await Eventually(() => raw.HasItems, "raw ingredients for 'oats'");
            await search.AddCommand.RunAsync(raw.Items.Single());
            Assert.AreEqual("Add to meal", app.AmountPage.AcceptText);
            await app.EnterAmountAsync("1 1/2", "cup");
            Assert.AreEqual("1½ cups · 122 g · 460 kcal · raw", editor.Ingredients[0].Detail); // 121.5 g

            // A quarter of the milk carton.
            await editor.AddIngredientCommand.RunAsync();
            search = app.Navigation.Pushed<FoodSearchViewModel>();
            await search.ActivateAsync();
            await search.AddCommand.RunAsync(search.AllItems().Single(x => x.Name == "Milk"));
            await app.EnterAmountAsync("1/4", "package");
            Assert.AreEqual("¼ package · 250 g · 160 kcal", editor.Ingredients[1].Detail);

            // Changing the milk to 2 cups.
            await editor.EditIngredientCommand.RunAsync(editor.Ingredients[1]);
            Assert.AreEqual("package", app.AmountPage.SelectedUnit!.Name);
            Assert.AreEqual("0.25", app.AmountPage.Quantity);
            await app.EnterAmountAsync("2", "cup");
            Assert.AreEqual("2 cups · 487 g · 312 kcal", editor.Ingredients[1].Detail); // 1.03 g/ml

            await editor.SaveCommand.RunAsync();
            Assert.IsFalse(editor.HasError, editor.Error);
            var meal = (Meal)(await app.Backend.Consumables.Get((await app.Backend.ConsumableQueries.Search("Porridge")).Single().Id))!;
            Assert.AreEqual("1½ cups", meal.Ingredients[0].AmountText);
            Assert.AreEqual("2 cups", meal.Ingredients[1].AmountText);
            Assert.AreEqual(121.5m, meal.Ingredients[0].Grams);

            // Reopening the meal shows the amounts as entered.
            var reopened = app.Get<MealEditorViewModel>();
            reopened.Edit(meal);
            StringAssert.StartsWith(reopened.Ingredients[0].Detail, "1½ cups");
        }

        [TestMethod]
        public async Task Part_of_a_package_can_be_logged()
        {
            var app = new UiApp();
            var milk = Milk();
            await app.Backend.Consumables.Add(milk);
            var search = app.Get<FoodSearchViewModel>();
            await search.ActivateAsync();
            Assert.AreEqual("Food", search.AllItems().Single().BadgeText);
            Assert.AreEqual("Scanned · glass 200 g · package 1,000 g", search.AllItems().Single().Subtitle);

            await search.AddCommand.RunAsync(search.AllItems().Single());
            await app.EnterAmountAsync("½", "package");

            Assert.AreEqual(500m, (await Foods.Intake(app)).Single().AmountGrams);
        }

        [TestMethod]
        public async Task A_refused_usda_key_points_to_the_setting()
        {
            var app = new UiApp(configure: s => s.AddSingleton<IFoodLookupService>(new RefusingLookup()));
            var search = app.Get<FoodSearchViewModel>();
            search.Query = "oats";
            await Eventually(() => search.Section(SearchGroup.Ingredients).Status.Contains("Profile › Food sources"), "the limit message");
            StringAssert.StartsWith(search.Section(SearchGroup.Ingredients).Status, "No ingredients match “oats”. Fake USDA has had too many searches");
            await Eventually(() => search.Section(SearchGroup.Packaged).Status.EndsWith("Fake DB refused the API key. Check it under Profile › Food sources."), "the refusal");
        }

        private sealed class RefusingLookup : IFoodLookupService
        {
            public string OnlineSourceName => "Fake DB";
            public string? SourceName(FoodKind kind) => kind == FoodKind.Raw ? "Fake USDA" : "Fake DB";
            public Task<Food?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default) => Task.FromResult<Food?>(null);
            public Task<IReadOnlyList<Food>> SearchRecentAsync(string query, FoodKind kind = FoodKind.Packaged, CancellationToken cancellationToken = default) =>
                Task.FromResult<IReadOnlyList<Food>>(Array.Empty<Food>());
            public Task<IReadOnlyList<Food>> SearchOnlineAsync(string query, FoodKind kind = FoodKind.Packaged, CancellationToken cancellationToken = default) =>
                throw new FoodSourceRefusedException(SourceName(kind)!, limitReached: kind == FoodKind.Raw);
            public Task<Food> ImportAsync(Food food) => throw new FoodSourceRefusedException("Fake", true);
        }

        [TestMethod]
        public async Task The_food_editor_sets_the_kind_package_and_cup_weight()
        {
            var app = new UiApp();
            var vm = app.Get<FoodEditorViewModel>();
            vm.StartNew();
            Assert.IsTrue(vm.IsPackaged);
            StringAssert.Contains(vm.KindHint, "package");
            vm.Name = "Flour";
            vm.Calories = "364";
            vm.KindIndex = 1;
            Assert.IsFalse(vm.IsPackaged);
            vm.PackageGrams = "1000"; // ignored for raw ingredients
            vm.CupGrams = "heavy";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("A cup should weigh between 1 and 1000 g.", vm.Error);
            vm.CupGrams = "125";
            await vm.SaveCommand.RunAsync();
            Assert.IsFalse(vm.HasError, vm.Error);

            var flour = (Food)(await app.Backend.Consumables.Get((await app.Backend.ConsumableQueries.Search("Flour")).Single().Id))!;
            Assert.AreEqual(FoodKind.Raw, flour.Kind);
            Assert.IsNull(flour.PackageGrams);
            Assert.AreEqual(125m, Math.Round(flour.Measures.Find("cup")!.Grams, 1));

            // A USDA food keeps its measures and source; an unchanged cup weight keeps the exact density.
            var oats = Foods.RawOats();
            oats.DensityGramsPerMl = 0.3424m;
            oats.Portions.Add(new Serving("handful", 30));
            await app.Backend.Consumables.Add(oats);
            var edit = app.Get<FoodEditorViewModel>();
            edit.Edit(oats);
            Assert.AreEqual(1, edit.KindIndex);
            Assert.AreEqual("81", edit.CupGrams);
            Assert.AreEqual("Also measured as: handful (30 g).", edit.PortionsNote);
            Assert.IsTrue(edit.HasPortionsNote);
            edit.KindIndex = 0;
            edit.PackageGrams = "0";
            await edit.SaveCommand.RunAsync();
            Assert.AreEqual("The package must weigh more than 0 g.", edit.Error);
            edit.PackageGrams = "500";
            await edit.SaveCommand.RunAsync();
            var saved = (Food)(await app.Backend.Consumables.Get(oats.Id))!;
            Assert.AreEqual(0.3424m, saved.DensityGramsPerMl);
            Assert.AreEqual("usda:173904", saved.SourceId);
            Assert.AreEqual("handful", saved.Portions.Single().Label);
            Assert.AreEqual(500m, saved.PackageGrams);
            Assert.AreEqual(FoodKind.Packaged, saved.Kind);
        }

        [TestMethod]
        public async Task The_usda_key_is_set_in_the_profile()
        {
            var app = new UiApp();
            var profile = app.Get<ProfileViewModel>();
            Assert.IsFalse(profile.HasOwnUsdaKey);
            StringAssert.StartsWith(profile.UsdaKeyText, "Shared demo key");

            await profile.EditUsdaKeyCommand.RunAsync(); // cancelled
            app.Dialogs.Texts.Enqueue(" abcdef123 ");
            await profile.EditUsdaKeyCommand.RunAsync();
            Assert.AreEqual("abcdef123", app.FoodSources.UsdaApiKey);
            Assert.AreEqual("Your key ··f123", profile.UsdaKeyText);

            await profile.EditUsdaKeyCommand.RunAsync(); // choice cancelled
            app.Dialogs.Choices.Enqueue("Enter a different key");
            app.Dialogs.Texts.Enqueue("xy");
            await profile.EditUsdaKeyCommand.RunAsync();
            Assert.AreEqual("Your key ··xy", profile.UsdaKeyText);

            app.Dialogs.Choices.Enqueue("Use the shared demo key");
            await profile.EditUsdaKeyCommand.RunAsync();
            Assert.IsNull(app.FoodSources.UsdaApiKey);
            Assert.IsFalse(profile.HasOwnUsdaKey);
        }
    }
}

namespace Tests.Presentation
{
    [TestClass]
    public class CatalogSearchTests : UiTest
    {
        [TestMethod]
        public async Task The_built_in_catalog_is_found_by_search_but_not_listed_as_my_foods()
        {
            var app = new UiApp();
            await global::Infrastructure.Persistence.UsdaCatalogSeeder.SeedAsync(app.Backend.Db);
            await app.Backend.Consumables.Add(Foods.Oats());

            var food = app.Get<FoodViewModel>();
            await food.ActivateAsync();
            Assert.AreEqual("Oats", food.Foods.Single().Name);

            var search = app.Get<FoodSearchViewModel>();
            await search.ActivateAsync();
            Assert.AreEqual("Oats", search.AllItems().Single().Name); // nothing typed: only my own

            search.Query = "basil";
            await Eventually(() => search.AllItems().Any(x => x.Name == "Spices, basil, dried"), "the catalog's basil");
            var basil = search.AllItems().First(x => x.Name == "Spices, basil, dried");
            Assert.AreEqual("Raw", basil.BadgeText);
            StringAssert.StartsWith(basil.Subtitle, "Built-in · USDA");

            search.Query = "raw";
            await Eventually(() => search.Section(SearchGroup.Ingredients).Items.Count == FoodSearchViewModel.MaxCatalogResults, "a capped list");
            search.Query = "oat";
            await Eventually(() => search.AllItems().Count > 1 && search.AllItems()[0].Name == "Oats", "my own food first");

            // Building a meal: ingredients come first, and the catalog has the basics.
            var picking = app.Get<FoodSearchViewModel>();
            picking.PickIngredient(_ => Task.CompletedTask);
            picking.Query = "chicken";
            await Eventually(() => picking.AllItems().Count > 0, "chicken from the catalog");
            Assert.AreEqual(SearchGroup.Ingredients, picking.Sections[0].Group);
            Assert.IsTrue(picking.Sections[0].Items.All(x => x.Name.Contains("chicken", StringComparison.OrdinalIgnoreCase)));
            StringAssert.StartsWith(picking.Sections[0].Items[0].Name, "Chicken");

            // A catalog food logged by the cup.
            await search.AddCommand.RunAsync(search.AllItems().First(x => x.Name == "Cereals, oats, regular and quick, not fortified, dry"));
            Assert.IsTrue(app.AmountPage.Units.Any(x => x.Name == "cup"));
            await app.EnterAmountAsync("1", "cup");
            Assert.AreEqual(81m, (await Foods.Intake(app)).Single().AmountGrams);

            // Editing a catalog food makes it the user's own.
            var oats = (Food)(await app.Backend.Consumables.Get((await app.Backend.ConsumableQueries.FindBySourceId("usda:173904"))!.Id))!;
            var editor = app.Get<FoodEditorViewModel>();
            editor.Edit(oats);
            editor.Name = "Rolled oats";
            await editor.SaveCommand.RunAsync();
            await food.ActivateAsync();
            CollectionAssert.AreEquivalent(new[] { "Oats", "Rolled oats" }, food.Foods.Select(x => x.Name).ToArray());
        }
    }
}
