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

        /// <summary>Asks for an amount in grams, suggesting a serving or portion.</summary>
        public Task<decimal?> PromptGramsAsync(Consumable consumable, string accept = "Add") =>
            _dialogs.PromptNumberAsync(consumable.Name, AmountHint(consumable), consumable.DefaultAmountGrams ?? 100, accept);

        /// <summary>Asks how much was eaten and logs it. True if something was logged.</summary>
        public async Task<bool> LogAsync(Consumable consumable)
        {
            var grams = await PromptGramsAsync(consumable);
            if (grams == null) return false;

            await _tracking.AddIntakeEntry(consumable, grams.Value);
            return true;
        }

        /// <summary>
        /// Scan, then log. True if something was logged right away; if the product is unknown,
        /// offers to enter it and logs it once it's saved.
        /// </summary>
        public async Task<bool> ScanAndLogAsync()
        {
            var barcode = await _scanner.ScanAsync();
            if (barcode == null) return false;

            var food = await LookupAsync(barcode);
            if (food != null)
                return await LogAsync(food);

            await OfferToCreateAsync(barcode, async saved => await LogAsync(saved));
            return false;
        }

        /// <summary>Scan to add a product to "My foods" without logging it.</summary>
        public async Task ScanIntoLibraryAsync(Func<Task>? onAdded = null)
        {
            var barcode = await _scanner.ScanAsync();
            if (barcode == null) return;

            var food = await LookupAsync(barcode);
            if (food != null)
            {
                await _dialogs.AlertAsync(food.Name, "Saved to your foods.");
                if (onAdded != null) await onAdded();
            }
            else
            {
                await OfferToCreateAsync(barcode, _ => onAdded?.Invoke() ?? Task.CompletedTask);
            }
        }

        /// <summary>Scan an ingredient and ask for its weight.</summary>
        public async Task<DraftIngredient?> ScanIngredientAsync()
        {
            var barcode = await _scanner.ScanAsync();
            if (barcode == null) return null;

            var food = await LookupAsync(barcode);
            if (food == null)
            {
                await _dialogs.AlertAsync("Not found", $"No product with barcode {barcode}. Create it under Food › My foods, then add it by search.");
                return null;
            }

            var grams = await PromptGramsAsync(food, "Add to meal");
            return grams == null ? null : new DraftIngredient(food, grams.Value);
        }

        public static string AmountHint(Consumable consumable) => consumable switch
        {
            Meal { PortionGrams: { } portion } meal =>
                $"Grams. 1 portion = {Format.Number(portion)} g, whole recipe = {Format.Number(meal.TotalWeightGrams)} g.",
            Meal meal when meal.TotalWeightGrams > 0 =>
                $"Grams. Whole recipe = {Format.Number(meal.TotalWeightGrams)} g.",
            Food { Serving: { } serving } =>
                $"Grams. 1 {serving.Label} = {Format.Number(serving.Grams)} g.",
            _ => "Amount in grams."
        };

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
