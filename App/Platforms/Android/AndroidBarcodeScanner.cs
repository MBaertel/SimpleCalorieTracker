using Android.Gms.Common.Apis;
using Android.Gms.Tasks;
using Microsoft.Maui.ApplicationModel;
using Xamarin.Google.MLKit.Vision.Barcode.Common;
using Xamarin.Google.MLKit.Vision.CodeScanner;
using Task = System.Threading.Tasks.Task;

namespace App.Platforms.Android
{
    /// <summary>
    /// Scans with the camera, using Google's code scanner (ML Kit, in Google Play services): it shows its own camera
    /// screen, so the app needs no camera permission. Product barcodes only (EAN and UPC). Where the scanner isn't
    /// available (no Play services, or its module couldn't be downloaded), the number is typed in instead.
    /// </summary>
    public sealed class AndroidBarcodeScanner : IBarcodeScanner
    {
        private readonly ManualBarcodeEntry _manual;
        private readonly IDialogService _dialogs;

        public AndroidBarcodeScanner(IDialogService dialogs)
        {
            _dialogs = dialogs;
            _manual = new ManualBarcodeEntry(dialogs);
        }

        public async Task<string?> ScanAsync()
        {
            var activity = Platform.CurrentActivity;
            if (activity == null) return await _manual.ScanAsync();

            var options = new GmsBarcodeScannerOptions.Builder()
                .SetBarcodeFormats(Barcode.FormatEan13, Barcode.FormatEan8, Barcode.FormatUpcA, Barcode.FormatUpcE)
                .EnableAutoZoom()
                .Build();
            var scanner = GmsBarcodeScanning.GetClient(activity, options);

            var listener = new ScanListener();
            scanner.StartScan()
                .AddOnSuccessListener(listener)
                .AddOnCanceledListener(listener)
                .AddOnFailureListener(listener);

            ScanResult result;
            try
            {
                result = await listener.Result;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Camera scanner failed: {ex}");
                result = ScanResult.Failed;
            }

            switch (result.Outcome)
            {
                case ScanOutcome.Scanned:
                    var digits = new string((result.Code ?? string.Empty).Where(char.IsDigit).ToArray());
                    return digits.Length == 0 ? null : digits;
                case ScanOutcome.Cancelled:
                    return null;
                default:
                    var type = await _dialogs.ConfirmAsync("Camera scanner unavailable",
                        "The barcode scanner couldn't start on this device. Type the number under the barcode instead?", "Type it");
                    return type ? await _manual.ScanAsync() : null;
            }
        }

        private enum ScanOutcome { Scanned, Cancelled, Failed }

        private sealed record ScanResult(ScanOutcome Outcome, string? Code = null)
        {
            public static readonly ScanResult Failed = new(ScanOutcome.Failed);
        }

        private sealed class ScanListener : Java.Lang.Object, IOnSuccessListener, IOnCanceledListener, IOnFailureListener
        {
            private readonly TaskCompletionSource<ScanResult> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public Task<ScanResult> Result => _result.Task;

            public void OnSuccess(Java.Lang.Object? value) =>
                _result.TrySetResult(value is Barcode barcode
                    ? new ScanResult(ScanOutcome.Scanned, barcode.RawValue)
                    : new ScanResult(ScanOutcome.Cancelled));

            public void OnCanceled() => _result.TrySetResult(new ScanResult(ScanOutcome.Cancelled));

            public void OnFailure(Java.Lang.Exception e)
            {
                System.Diagnostics.Debug.WriteLine($"Camera scanner failed: {e}");
                // Closing the scanner screen can also arrive as a failure with the "cancelled" status.
                _result.TrySetResult(e is ApiException { StatusCode: CommonStatusCodes.Canceled }
                    ? new ScanResult(ScanOutcome.Cancelled)
                    : ScanResult.Failed);
            }
        }
    }
}
