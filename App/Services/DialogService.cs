using System.Globalization;

namespace App.Services
{
    public sealed class DialogService : IDialogService
    {
        public async Task<decimal?> PromptNumberAsync(string title, string message, decimal? initialValue = null, string accept = "Add")
        {
            var text = await PromptTextAsync(title, message,
                initialValue is { } v ? Math.Round(v, 1).ToString("0.#", CultureInfo.CurrentCulture) : null,
                accept, InputKind.Numeric);

            return Parse.PositiveDecimal(text);
        }

        public async Task<string?> PromptTextAsync(string title, string message, string? initialValue = null, string accept = "OK", InputKind kind = InputKind.Text)
        {
            var text = await CurrentPage.DisplayPromptAsync(
                title,
                message,
                accept: accept,
                cancel: "Cancel",
                initialValue: initialValue ?? string.Empty,
                keyboard: kind == InputKind.Numeric ? Keyboard.Numeric : Keyboard.Default);

            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel = "Cancel") =>
            CurrentPage.DisplayAlertAsync(title, message, accept, cancel);

        public Task AlertAsync(string title, string message) =>
            CurrentPage.DisplayAlertAsync(title, message, "OK");

        public async Task<string?> ChooseAsync(string title, params string[] options)
        {
            var choice = await CurrentPage.DisplayActionSheetAsync(title, "Cancel", null, options);
            return options.Contains(choice) ? choice : null;
        }

        private static Page CurrentPage
        {
            get
            {
                var root = Application.Current?.Windows.FirstOrDefault()?.Page
                    ?? throw new InvalidOperationException("No window is open.");
                // A popup (modal page) is on top of the pushed pages when one is open.
                return root.Navigation.ModalStack.LastOrDefault() ?? root.Navigation.NavigationStack.LastOrDefault() ?? root;
            }
        }
    }
}
