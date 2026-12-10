namespace Presentation.Services
{
    /// <summary>Reads a product barcode. Returns null when cancelled.</summary>
    public interface IBarcodeScanner
    {
        Task<string?> ScanAsync();
    }

    /// <summary>
    /// Asks for the number printed under the barcode. Stand-in until a camera scanner
    /// (e.g. ZXing.Net.Maui on Android/iOS) is plugged in behind <see cref="IBarcodeScanner"/>.
    /// </summary>
    public sealed class ManualBarcodeEntry : IBarcodeScanner
    {
        private readonly IDialogService _dialogs;

        public ManualBarcodeEntry(IDialogService dialogs)
        {
            _dialogs = dialogs;
        }

        public async Task<string?> ScanAsync()
        {
            var text = await _dialogs.PromptTextAsync("Barcode", "Enter the number under the barcode.", accept: "Look up", kind: InputKind.Numeric);
            var digits = text == null ? string.Empty : new string(text.Where(char.IsDigit).ToArray());
            return digits.Length == 0 ? null : digits;
        }
    }
}
