using Domain.Foods;
using Domain.Tracking;
using Domain.Types;
using Microsoft.Extensions.DependencyInjection;
using ApplicationLibrary.Foods;
using Presentation.Services;
using Presentation.ViewModels;
using static Tests.Presentation.CommandExtensions;

namespace Tests.Presentation
{
    [TestClass]
    public class FoodViewModelTests : UiTest
    {
        [TestMethod]
        public async Task Lists_foods_meals_and_supplements()
        {
            var app = new UiApp();
            var oats = Foods.Oats("111");
            await app.Backend.Consumables.Add(oats);
            var porridge = new Meal(Guid.NewGuid(), "Porridge", null, "", new[] { new Ingredient(oats, 100) }, portions: 2);
            await app.Backend.Consumables.Add(porridge);
            var multi = new Supplement(Guid.NewGuid(), "Multi", "tablet", MicronutrientAmounts.From(new Dictionary<Micronutrient, decimal>
            {
                [Micronutrient.VitaminD] = 20, [Micronutrient.Iron] = 14, [Micronutrient.Sodium] = 5,
            }));
            await app.Backend.Supplements.Add(multi);
            var food = app.Get<FoodViewModel>();
            await food.ActivateAsync();

            Assert.IsTrue(food.IsMeals);
            Assert.AreEqual("Your meals · 1", food.MealsHeader);
            Assert.AreEqual("Your foods · 1", food.FoodsHeader);
            Assert.AreEqual("Your supplements · 1", food.SupplementsHeader);
            Assert.IsTrue(food.HasMeals && food.HasFoods && food.HasSupplements);
            Assert.AreEqual("kcal/portion", food.Meals[0].CaloriesUnit);
            Assert.AreEqual("1 tablet · 20 µg Vitamin D · 14 mg Iron · +1 more", food.Supplements[0].Detail);
            Assert.IsFalse(food.Supplements[0].IsTaken);

            await food.LogSupplementCommand.RunAsync(food.Supplements[0]);
            Assert.AreEqual("Taken today", food.Supplements[0].TakenText);
            await food.LogSupplementCommand.RunAsync(food.Supplements[0]);
            Assert.AreEqual("Taken today ×2", food.Supplements[0].TakenText);

            food.SelectedSegment = 2;
            Assert.IsTrue(food.IsSupplements);
            food.SelectedSegment = 1;
            Assert.IsTrue(food.IsFoods);
            food.ShowMeals();
            Assert.IsTrue(food.IsMeals);
            Assert.AreEqual(3, food.Segments.Count);

            await food.OpenMealCommand.RunAsync(food.Meals[0]);
            Assert.AreEqual("Edit meal", app.Navigation.Pushed<MealEditorViewModel>().Title);
            await food.OpenFoodCommand.RunAsync(food.Foods[0]);
            Assert.AreEqual("Edit food", app.Navigation.Pushed<FoodEditorViewModel>().Title);
            await food.OpenSupplementCommand.RunAsync(food.Supplements[0]);
            Assert.AreEqual("Edit supplement", app.Navigation.Pushed<SupplementEditorViewModel>().Title);
            // Gone in the meantime: nothing opens.
            var stale = food.Supplements[0];
            await app.Backend.Supplements.Delete(multi.Id);
            await food.OpenSupplementCommand.RunAsync(stale);
            await food.LogSupplementCommand.RunAsync(stale);
            await food.OpenMealCommand.RunAsync(food.Foods[0]); // a food isn't a meal
            await food.OpenFoodCommand.RunAsync(food.Meals[0]);
            Assert.AreEqual(3, app.Navigation.Stack.Count);

            await food.SearchCommand.RunAsync();
            await food.CreateFoodCommand.RunAsync();
            await food.AddSupplementCommand.RunAsync();
            Assert.AreEqual("Create food", app.Navigation.Stack.OfType<FoodEditorViewModel>().Last().Title);
            Assert.AreEqual("Add supplement", app.Navigation.Pushed<SupplementEditorViewModel>().Title);
            app.Navigation.Pushed<FoodSearchViewModel>();
        }

        [TestMethod]
        public async Task Cooking_now_follows_the_meal_draft()
        {
            var app = new UiApp();
            await app.Backend.Consumables.Add(Foods.Oats("111"));
            var food = app.Get<FoodViewModel>();
            await food.ActivateAsync();
            Assert.IsFalse(food.HasDraft);

            app.Scanner.Codes.Enqueue("111");
            await food.ScanIngredientCommand.RunAsync();
            await app.EnterAmountAsync("100");
            await food.ScanIngredientCommand.RunAsync(); // cancelled scan
            Assert.IsTrue(food.HasDraft);
            Assert.AreEqual("New meal", food.DraftTitle);
            Assert.AreEqual("1 ingredient · 370 kcal so far", food.DraftSubtitle);

            var draft = app.Get<MealDraft>();
            draft.Update("Breakfast", "", "");
            draft.Add(new DraftIngredient(draft.Ingredients[0].Consumable, 50));
            Assert.AreEqual("Breakfast", food.DraftTitle);
            Assert.AreEqual("2 ingredients · 555 kcal so far", food.DraftSubtitle);

            await food.ContinueMealCommand.RunAsync();
            Assert.AreEqual("Breakfast", app.Navigation.Pushed<MealEditorViewModel>().Name);
            await food.CreateMealCommand.RunAsync();
            Assert.AreEqual(2, app.Navigation.Stack.Count);
        }

        [TestMethod]
        public async Task Scanning_a_product_refreshes_my_foods()
        {
            var app = new UiApp();
            app.Backend.Online.Products["222"] = new Food(Guid.NewGuid(), "Cola", null, "", new Nutrition(42, 0, 10.6m, 0, 10.6m, 0, 0), "222");
            var food = app.Get<FoodViewModel>();
            await food.ActivateAsync();
            app.Scanner.Codes.Enqueue("222");
            await food.ScanProductCommand.RunAsync();
            Assert.AreEqual("Cola", food.Foods.Single().Name);
            Assert.AreEqual("Scanned", food.Foods[0].Subtitle);
        }
    }

    [TestClass]
    public class MealEditorViewModelTests : UiTest
    {
        [TestMethod]
        public async Task A_new_meal_lives_in_the_draft_until_saved()
        {
            var app = new UiApp();
            var oats = Foods.Oats("111");
            await app.Backend.Consumables.Add(oats);
            var vm = app.Get<MealEditorViewModel>();
            vm.StartNew();
            Assert.AreEqual("New meal", vm.Title);
            Assert.AreEqual("Discard meal", vm.DiscardText);
            Assert.AreEqual("Add the ingredients as you cook.", vm.TotalsText);

            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Give the meal a name.", vm.Error);
            vm.Name = "Porridge";
            Assert.AreEqual("Porridge", app.Get<MealDraft>().Name);
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Add at least one ingredient.", vm.Error);

            app.Scanner.Codes.Enqueue("111");
            await vm.ScanIngredientCommand.RunAsync();
            await app.EnterAmountAsync("100");
            await vm.ScanIngredientCommand.RunAsync(); // cancelled
            Assert.AreEqual("Ingredients · 1", vm.IngredientsHeader);
            Assert.AreEqual("100 g · 370 kcal", vm.Ingredients[0].Detail);
            Assert.AreEqual("100 (sum of ingredients)", vm.RawWeightPlaceholder);

            // Picking an ingredient through the search page.
            await vm.AddIngredientCommand.RunAsync();
            var search = app.Navigation.Pushed<FoodSearchViewModel>();
            Assert.AreEqual("Add ingredient", search.Title);
            await search.ActivateAsync();
            await search.AddCommand.RunAsync(search.AllItems().Single());
            await app.EnterAmountAsync("50");
            Assert.AreEqual(2, vm.Ingredients.Count);
            Assert.IsTrue(vm.HasIngredients);

            // Editing starts from the amount as entered.
            await vm.EditIngredientCommand.RunAsync(vm.Ingredients[0]);
            Assert.AreEqual("Save", app.AmountPage.AcceptText);
            Assert.AreEqual("100", app.AmountPage.Quantity);
            Assert.AreEqual("g", app.AmountPage.SelectedUnit!.Name);
            await app.EnterAmountAsync("200");
            await vm.EditIngredientCommand.RunAsync(vm.Ingredients[0]);
            await app.CancelAmountAsync();
            vm.RemoveIngredientCommand.Execute(vm.Ingredients[1]);
            Assert.AreEqual("200 g · 740 kcal", vm.Ingredients.Single().Detail);
            StringAssert.StartsWith(vm.TotalsText, "740 kcal · 26 g protein");

            vm.CookedWeight = "0";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("The cooked weight must be more than 0 g.", vm.Error);
            vm.CookedWeight = "400";
            vm.Portions = "1.5";
            await vm.SaveCommand.RunAsync();
            Assert.AreEqual("Portions must be a whole number of 1 or more.", vm.Error);
            vm.Portions = "2";
            Assert.AreEqual("185 kcal/100 g from 400 g · 2 portions of 200 g (370 kcal)", vm.PreviewText);
            vm.Portions = "";
            Assert.AreEqual("185 kcal/100 g from 400 g", vm.PreviewText);

            // Leaving and coming back keeps the draft.
            var again = app.Get<MealEditorViewModel>();
            again.StartNew();
            await again.ActivateAsync();
            Assert.AreEqual("Porridge", again.Name);
            Assert.AreEqual("400", again.CookedWeight);
            Assert.AreEqual(1, again.Ingredients.Count);

            await again.SaveCommand.RunAsync();
            Assert.IsFalse(app.Get<MealDraft>().IsStarted);
            var saved = (await app.Backend.ConsumableQueries.Search("Porridge")).Single();
            var meal = (Meal)(await app.Backend.Consumables.Get(saved.Id))!;
            Assert.AreEqual(400m, meal.CookedWeightGrams);
        }

        [TestMethod]
        public async Task Discarding_a_draft_asks_once_it_has_content()
        {
            var app = new UiApp();
            var vm = app.Get<MealEditorViewModel>();
            vm.StartNew();
            await vm.DiscardCommand.RunAsync(); // empty: no question
            Assert.AreEqual(0, app.Dialogs.Prompts.Count);
            Assert.AreEqual(1, app.Navigation.Pops);

            vm.StartNew();
            vm.Name = "Soup";
            await vm.DiscardCommand.RunAsync(); // declined
            Assert.IsTrue(app.Get<MealDraft>().IsStarted);
            app.Dialogs.Confirms.Enqueue(true);
            await vm.DiscardCommand.RunAsync();
            Assert.IsFalse(app.Get<MealDraft>().IsStarted);
            Assert.AreEqual(2, app.Navigation.Pops);
        }

        [TestMethod]
        public async Task An_existing_meal_is_edited_in_a_copy_and_can_be_deleted()
        {
            var app = new UiApp();
            var oats = Foods.Oats();
            await app.Backend.Consumables.Add(oats);
            var meal = new Meal(Guid.NewGuid(), "Porridge", "Warm", "", new[] { new Ingredient(oats, 100) }, cookedWeightGrams: 300, portions: 3);
            await app.Backend.Consumables.Add(meal);
            var outer = new Meal(Guid.NewGuid(), "Brunch", null, "", new[] { new Ingredient(meal, 150) });
            await app.Backend.Consumables.Add(outer);
            var vm = app.Get<MealEditorViewModel>();

            vm.Edit(meal);
            Assert.AreEqual("Edit meal", vm.Title);
            Assert.AreEqual("Delete meal", vm.DiscardText);
            Assert.AreEqual("300", vm.CookedWeight);
            Assert.AreEqual("3", vm.Portions);
            await vm.ActivateAsync(); // an existing meal isn't reloaded from the draft
            Assert.AreEqual("Porridge", vm.Name);

            // The search for an ingredient leaves out the meal itself.
            await vm.AddIngredientCommand.RunAsync();
            var search = app.Navigation.Pushed<FoodSearchViewModel>();
            await search.ActivateAsync();
            Assert.IsFalse(search.AllItems().Any(x => x.Id == meal.Id));
            await search.AddCommand.RunAsync(search.AllItems().Single(x => x.Name == "Oats"));
            await app.CancelAmountAsync();
            Assert.AreEqual(1, vm.Ingredients.Count);
            await search.AddCommand.RunAsync(search.AllItems().Single(x => x.Name == "Oats"));
            await app.EnterAmountAsync("50");
            await vm.EditIngredientCommand.RunAsync(vm.Ingredients[0]);
            await app.EnterAmountAsync("120");
            vm.RemoveIngredientCommand.Execute(vm.Ingredients[1]);
            Assert.IsFalse(app.Get<MealDraft>().IsStarted); // the draft is untouched
            await vm.SaveCommand.RunAsync();
            var saved = (Meal)(await app.Backend.Consumables.Get(meal.Id))!;
            Assert.AreEqual(120m, saved.Ingredients.Single().Grams);
            Assert.AreEqual("Warm", saved.Description);

            vm.Edit(saved);
            await vm.DiscardCommand.RunAsync(); // declined
            app.Dialogs.Confirms.Enqueue(true);
            await vm.DiscardCommand.RunAsync(); // part of another meal
            Assert.AreEqual("Can't delete", app.Dialogs.Alerts.Single().Title);

            vm.Edit((Meal)(await app.Backend.Consumables.Get(outer.Id))!);
            app.Dialogs.Confirms.Enqueue(true);
            await vm.DiscardCommand.RunAsync();
            Assert.IsNull(await app.Backend.Consumables.Get(outer.Id));
        }
    }

    [TestClass]
    public class FoodSearchViewModelTests : UiTest
    {
        [TestMethod]
        public async Task Products_found_before_are_listed_first_and_still_found_offline()
        {
            var app = new UiApp();
            app.Backend.Online.Products["333"] = new Food(Guid.NewGuid(), "Oat bar", "Crunchy", "", new Nutrition(420, 8, 60, 15, 20, 0.2m, 5), "333");
            var first = app.Get<FoodSearchViewModel>();
            first.Query = "oat bar";
            await Eventually(() => first.Section(SearchGroup.Packaged).Items.Count == 1, "online result");

            // Later: a new product online, and a kept one; the kept one comes first.
            app.Backend.Online.Products["444"] = new Food(Guid.NewGuid(), "Oat bar mini", null, "", new Nutrition(400, 8, 60, 14, 20, 0.2m, 5), "444");
            var search = app.Get<FoodSearchViewModel>();
            var packaged = search.Section(SearchGroup.Packaged);
            search.Query = "oat bar";
            await Eventually(() => packaged.Items.Count == 2, "kept and online results");
            CollectionAssert.AreEqual(new[] { "Oat bar", "Oat bar mini" }, packaged.Items.Select(x => x.Name).ToArray());

            // Kept results show from the first letters, before the online search starts.
            search.Query = "oa";
            await Eventually(() => packaged.Status == "Type at least 3 letters to search Fake DB.", "kept results for two letters");
            CollectionAssert.AreEqual(new[] { "Oat bar", "Oat bar mini" }, packaged.Items.Select(x => x.Name).ToArray());

            // Offline: what was found before is still there, and can be added.
            var offline = new UiApp(configure: s => s.AddSingleton<IFoodLookupService>(new OfflineLookup(app.Backend.Lookup)));
            search = offline.Get<FoodSearchViewModel>();
            packaged = search.Section(SearchGroup.Packaged);
            search.Query = "oat bar";
            await Eventually(() => packaged.Status == "Couldn't reach Fake DB.", "the failed online search");
            CollectionAssert.AreEqual(new[] { "Oat bar", "Oat bar mini" }, packaged.Items.Select(x => x.Name).ToArray());
        }

        /// <summary>Kept results from another app's lookup; the online source can't be reached.</summary>
        private sealed class OfflineLookup : IFoodLookupService
        {
            private readonly IFoodLookupService _kept;
            public OfflineLookup(IFoodLookupService kept) => _kept = kept;
            public string OnlineSourceName => "Fake DB";
            public string? SourceName(FoodKind kind) => kind == FoodKind.Raw ? "Fake USDA" : "Fake DB";
            public Task<Food?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default) => throw new HttpRequestException("offline");
            public Task<IReadOnlyList<Food>> SearchRecentAsync(string query, FoodKind kind = FoodKind.Packaged, CancellationToken cancellationToken = default) =>
                _kept.SearchRecentAsync(query, kind, cancellationToken);
            public Task<IReadOnlyList<Food>> SearchOnlineAsync(string query, FoodKind kind = FoodKind.Packaged, CancellationToken cancellationToken = default) =>
                throw new HttpRequestException("offline");
            public Task<Food> ImportAsync(Food food) => throw new HttpRequestException("offline");
        }

        [TestMethod]
        public async Task Searches_this_device_and_online_as_you_type()
        {
            var app = new UiApp();
            await app.Backend.Consumables.Add(Foods.Oats());
            var oats2 = new Food(Guid.NewGuid(), "Oat milk", null, "", new Nutrition(45, 1, 7, 1.5m, 4, 0.1m, 0.5m));
            await app.Backend.Consumables.Add(oats2);
            await app.Backend.Consumables.Add(new Meal(Guid.NewGuid(), "Overnight oats", null, "", new[] { new Ingredient(oats2, 200) }));
            app.Backend.Online.Products["333"] = new Food(Guid.NewGuid(), "Oat bar", "Crunchy", "", new Nutrition(420, 8, 60, 15, 20, 0.2m, 5), "333");
            app.Backend.RawOnline.Products["oats"] = Foods.RawOats();
            var search = app.Get<FoodSearchViewModel>();
            await search.ActivateAsync();

            Assert.AreEqual("Add to today", search.Title);
            CollectionAssert.AreEqual(new[] { "Meals", "Pre-packaged", "Ingredients" }, search.Sections.Select(x => x.Header).ToArray());
            var meals = search.Section(SearchGroup.Meals);
            var packaged = search.Section(SearchGroup.Packaged);
            var raw = search.Section(SearchGroup.Ingredients);
            Assert.AreEqual("Overnight oats", meals.Items.Single().Name);
            CollectionAssert.AreEqual(new[] { "Oat milk", "Oats" }, packaged.Items.Select(x => x.Name).ToArray());
            Assert.IsFalse(raw.HasItems);
            Assert.AreEqual("Type at least 3 letters to search Fake DB.", packaged.Status);
            Assert.AreEqual("No ingredients saved yet. Type at least 3 letters to search Fake USDA.", raw.Status);
            Assert.IsFalse(meals.HasStatus);

            search.Query = "milk";
            await Eventually(() => search.AllItems().Count == 1, "local results for 'milk'");
            await Eventually(() => packaged.Status == "No matches in Fake DB.", "online search for 'milk'");
            Assert.AreEqual("No meals match “milk”.", meals.Status);

            // Saved and online results of the same kind share a group; online ones say where they come from.
            search.Query = "oat";
            await Eventually(() => packaged.Items.Count == 3 && raw.HasItems, "results for 'oat'");
            CollectionAssert.AreEqual(new[] { "Oat milk", "Oats", "Oat bar" }, packaged.Items.Select(x => x.Name).ToArray());
            StringAssert.StartsWith(packaged.Items[2].Subtitle, "Fake DB · Crunchy");
            Assert.AreEqual("Oats, rolled", raw.Items.Single().Name);
            Assert.AreEqual("Raw", raw.Items.Single().BadgeText);
            Assert.IsTrue(packaged.Items[1].ShowDivider);
            Assert.IsFalse(packaged.Items[2].ShowDivider);
            Assert.AreEqual(1, meals.Items.Count);

            search.FilterIndex = 3;
            Assert.IsTrue(meals.IsVisible);
            Assert.IsFalse(packaged.IsVisible || raw.IsVisible);
            Assert.IsTrue(search.AllItems().Single().IsMeal);
            search.FilterIndex = 2;
            await Eventually(() => search.AllItems().Count == 3, "pre-packaged only");
            Assert.IsFalse(meals.IsVisible || raw.IsVisible);
            search.FilterIndex = 1;
            await Eventually(() => search.AllItems().Select(x => x.Name).SequenceEqual(new[] { "Oats, rolled" }), "ingredients only");

            search.FilterIndex = 0;
            search.Query = "zzz";
            await Eventually(() => search.AllItems().Count == 0, "no local match");
            Assert.AreEqual("No meals match “zzz”.", meals.Status);
            await Eventually(() => packaged.Status == "No pre-packaged foods match “zzz”. No matches in Fake DB.", "no online match");
            search.Query = "";
            await Eventually(() => search.AllItems().Count == 3, "everything again");
            Assert.AreEqual(4, search.Filters.Count);
            Assert.IsFalse(string.IsNullOrEmpty(search.DateText));
        }

        [TestMethod]
        public async Task An_online_result_already_saved_is_shown_once()
        {
            var app = new UiApp();
            var saved = Foods.RawOats();
            await app.Backend.Consumables.Add(saved);
            app.Backend.RawOnline.Products["oats"] = Foods.RawOats(); // the same USDA food, as a fresh search result
            var search = app.Get<FoodSearchViewModel>();
            var raw = search.Section(SearchGroup.Ingredients);

            search.Query = "oats";
            await Eventually(() => raw.Status == string.Empty && raw.HasItems, "the online search");
            Assert.AreEqual(saved.Id, raw.Items.Single().Id);
        }

        [TestMethod]
        public async Task Adding_logs_the_item_and_closes()
        {
            var app = new UiApp();
            await app.Backend.Consumables.Add(Foods.Oats());
            app.Backend.Online.Products["333"] = new Food(Guid.NewGuid(), "Oat bar", null, "", new Nutrition(420, 8, 60, 15, 20, 0.2m, 5), "333");
            var search = app.Get<FoodSearchViewModel>();
            await search.ActivateAsync();

            await search.AddCommand.RunAsync(search.AllItems().Single());
            await app.CancelAmountAsync();
            Assert.AreEqual(1, app.Navigation.Pops); // only the amount page
            await search.AddCommand.RunAsync(search.AllItems().Single());
            await app.EnterAmountAsync("60");
            Assert.AreEqual(3, app.Navigation.Pops); // the amount page, then the search

            search.Query = "bar";
            var packaged = search.Section(SearchGroup.Packaged);
            await Eventually(() => packaged.Items.Any(x => x.Name == "Oat bar"), "online results");
            await search.AddCommand.RunAsync(packaged.Items.Single(x => x.Name == "Oat bar"));
            await app.EnterAmountAsync("40");
            await search.AddCommand.RunAsync(new ConsumableItem(Guid.NewGuid(), "?", false, "", "", "", 0, 0, 0, false)); // unknown
            Assert.AreEqual(5, app.Navigation.Pops);
            Assert.AreEqual(1, (await app.Backend.ConsumableQueries.Search("Oat bar")).Count); // saved for offline use

            var intake = await Foods.Intake(app);
            CollectionAssert.AreEquivalent(new[] { 60m, 40m }, intake.Select(x => x.AmountGrams!.Value).ToList());

            await search.BackCommand.RunAsync();
            Assert.AreEqual(6, app.Navigation.Pops);
        }

        [TestMethod]
        public async Task Scanning_and_creating_from_search()
        {
            var app = new UiApp();
            await app.Backend.Consumables.Add(Foods.Oats("111"));
            var search = app.Get<FoodSearchViewModel>();

            await search.ScanCommand.RunAsync(); // cancelled
            app.Scanner.Codes.Enqueue("111");
            await search.ScanCommand.RunAsync();
            await app.EnterAmountAsync("30");
            Assert.AreEqual(2, app.Navigation.Pops); // the amount page, then the search

            await search.CreateFoodCommand.RunAsync();
            var editor = app.Navigation.Pushed<FoodEditorViewModel>();
            editor.Name = "Toast";
            editor.Calories = "260";
            await editor.SaveCommand.RunAsync();
            await app.EnterAmountAsync("35");
            Assert.AreEqual(5, app.Navigation.Pops); // the editor, the amount page, then the search

            // Cancelling the amount keeps the search open.
            await search.CreateFoodCommand.RunAsync();
            editor = app.Navigation.Pushed<FoodEditorViewModel>();
            editor.Name = "Jam";
            editor.Calories = "250";
            await editor.SaveCommand.RunAsync();
            await app.CancelAmountAsync();
            Assert.AreEqual(7, app.Navigation.Pops);
            Assert.AreEqual(0, app.Navigation.Stack.Count);

            CollectionAssert.AreEquivalent(new[] { 30m, 35m }, (await Foods.Intake(app)).Select(x => x.AmountGrams!.Value).ToList());
        }

        [TestMethod]
        public async Task Picking_an_ingredient_by_scan_or_new_food()
        {
            var app = new UiApp();
            await app.Backend.Consumables.Add(Foods.Oats("111"));
            var picked = new List<(string, decimal)>();
            var search = app.Get<FoodSearchViewModel>();
            search.PickIngredient(x => { picked.Add((x.Consumable.Name, x.Grams)); return Task.CompletedTask; });
            Assert.AreEqual("Pick an ingredient, food or meal, then say how much", search.DateText);
            CollectionAssert.AreEqual(new[] { "Ingredients", "Pre-packaged", "Meals" }, search.Sections.Select(x => x.Header).ToArray());

            await search.ScanCommand.RunAsync(); // cancelled
            app.Scanner.Codes.Enqueue("111");
            await search.ScanCommand.RunAsync();
            await app.EnterAmountAsync("80");

            await search.CreateFoodCommand.RunAsync();
            var editor = app.Navigation.Pushed<FoodEditorViewModel>();
            editor.Name = "Raisins";
            editor.Calories = "300";
            await editor.SaveCommand.RunAsync();
            await app.EnterAmountAsync("20");

            CollectionAssert.AreEqual(new[] { ("Oats", 80m), ("Raisins", 20m) }, picked);
            Assert.AreEqual(0, (await Foods.Intake(app)).Count);
        }

        [TestMethod]
        public async Task An_unreachable_online_source_is_reported()
        {
            var app = new UiApp(configure: s => s.AddSingleton<IFoodLookupService, UnreachableLookup>());
            var search = app.Get<FoodSearchViewModel>();
            search.Query = "oats";
            await Eventually(() => search.Section(SearchGroup.Packaged).Status.EndsWith("Couldn't reach Fake DB."), "the failure message");
            await Eventually(() => search.Section(SearchGroup.Ingredients).Status.EndsWith("Couldn't reach Fake USDA."), "the failure message");
            Assert.IsFalse(search.Sections.Any(x => x.HasItems));
        }
    }
}
