using Presentation.Navigation;
using Presentation.Utils;
using Presentation.ViewModels;
using ApplicationLibrary.Foods;
using ApplicationLibrary.TrackingService;
using Domain.Foods;
using System.Diagnostics;

namespace Presentation.Services
{
    /// <summary>
    /// Flows shared by several screens: asking how much was eaten, and turning a barcode into a food
    /// (saved, looked up online, or entered by hand).
    /// </summary>
    public sealed class FoodActions
    {
        private readonly IDialogService _dialogs;
        private readonly ITrackingService _tracking;
        private readonly IFoodLookupService _lookup;
        private readonly IBarcodeScanner _scanner;
        private readonly INavigationService _navigation;

        public FoodActions(IDialogService dialogs, ITrackingService tracking, IFoodLookupService lookup,
            IBarcodeScanner scanner, INavigationService navigation)
        {
            _dialogs = dialogs;
            _tracking = tracking;
            _lookup = lookup;
            _scanner = scanner;
            _navigation = navigation;
        }

        /// <summary>
        /// Opens the amount popup (the food's name and picture; any unit it has: grams, cups, servings, part of the package…).
        /// <paramref name="onChosen"/> gets the amount as entered and its weight, after the popup has closed;
        /// it isn't called when the user closes it another way.
        /// </summary>
        public Task ChooseAmountAsync(Consumable consumable, string accept, Func<Amount, decimal, Task> onChosen, Amount? initial = null) =>
            _navigation.ShowPopupAsync<AmountViewModel>(vm => vm.Start(consumable, accept, onChosen, initial));

        /// <summary>
        /// Asks how much was eaten and logs it; then runs <paramref name="afterLogged"/> (e.g. to close the search).
        /// A food from an online source (or seen there before) is saved to the user's foods only once it is confirmed.
        /// </summary>
        public Task LogAsync(Consumable consumable, Func<Task>? afterLogged = null) =>
            ChooseAmountAsync(consumable, "Add", async (_, grams) =>
            {
                if (await SaveAsync(consumable) is not { } saved) return;
                await _tracking.AddIntakeEntry(saved, grams);
                if (afterLogged != null) await afterLogged();
            });

        /// <summary>
        /// Scan, then confirm and log. If the product is unknown, offers to enter it and logs it once it's saved.
        /// </summary>
        public async Task ScanAndLogAsync(Func<Task>? afterLogged = null)
        {
            var barcode = await _scanner.ScanAsync();
            if (barcode == null) return;

            var food = await LookupAsync(barcode);
            if (food != null)
            {
                await LogAsync(food, afterLogged);
                return;
            }

            await OfferToCreateAsync(barcode, saved => LogAsync(saved, afterLogged));
        }

        /// <summary>Scan to add a product to "My foods" without logging it.</summary>
        public async Task ScanIntoLibraryAsync(Func<Task>? onAdded = null)
        {
            var barcode = await _scanner.ScanAsync();
            if (barcode == null) return;

            var food = await LookupAsync(barcode);
            if (food != null)
            {
                if (await SaveAsync(food) is not { } saved) return;
                await _dialogs.AlertAsync(saved.Name, "Saved to your foods.");
                if (onAdded != null) await onAdded();
            }
            else
            {
                await OfferToCreateAsync(barcode, _ => onAdded?.Invoke() ?? Task.CompletedTask);
            }
        }

        /// <summary>Asks how much of a consumable goes into a meal (an online food is saved first, since the meal refers to it).</summary>
        public Task ChooseIngredientAmountAsync(Consumable consumable, Func<DraftIngredient, Task> onPicked, DraftIngredient? current = null) =>
            ChooseAmountAsync(consumable, current == null ? "Add to meal" : "Save",
                async (amount, grams) =>
                {
                    if (await SaveAsync(consumable) is not { } saved) return;
                    // Grams need no separate amount.
                    await onPicked(new DraftIngredient(saved, grams, amount.Unit == Measures.GramsName ? null : amount));
                },
                current?.Amount ?? (current != null ? Amount.InGrams(current.Grams) : null));

        /// <summary>Scan an ingredient and ask how much.</summary>
        public async Task ScanIngredientAsync(Func<DraftIngredient, Task> onPicked)
        {
            var barcode = await _scanner.ScanAsync();
            if (barcode == null) return;

            var food = await LookupAsync(barcode);
            if (food == null)
            {
                await _dialogs.AlertAsync("Not found", $"No product with barcode {barcode}. Create it under Food › My foods, then add it by search.");
                return;
            }

            await ChooseIngredientAmountAsync(food, onPicked);
        }

        /// <summary>
        /// The consumable as saved on the device: foods not saved yet (online results) are saved now. Null, after telling
        /// the user, if that fails.
        /// </summary>
        private async Task<Consumable?> SaveAsync(Consumable consumable)
        {
            if (consumable is not Food food) return consumable;
            try
            {
                return await _lookup.ImportAsync(food);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or FoodSourceRefusedException)
            {
                Debug.WriteLine($"Saving {food.Name} failed: {ex}");
                await _dialogs.AlertAsync("Couldn't save", $"“{food.Name}” couldn't be saved on this device. Try again.");
                return null;
            }
        }

        private async Task<Food?> LookupAsync(string barcode)
        {
            try
            {
                return await _lookup.FindByBarcodeAsync(barcode);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                Debug.WriteLine($"Barcode lookup failed: {ex}");
                await _dialogs.AlertAsync("Lookup failed", $"Couldn't reach {_lookup.OnlineSourceName}. Check your connection, or enter the product by hand.");
                return null;
            }
        }

        private async Task OfferToCreateAsync(string barcode, Func<Food, Task> onSaved)
        {
            var create = await _dialogs.ConfirmAsync("Not found",
                $"No product with barcode {barcode} on this device or in {_lookup.OnlineSourceName}. Enter it from the nutrition label?",
                "Create food");
            if (!create) return;

            await _navigation.PushAsync<FoodEditorViewModel>(vm => vm.StartNew(barcode, onSaved));
        }
    }
}
