namespace Presentation.Services
{
    /// <summary>What a text prompt expects, so the platform can show a suitable keyboard.</summary>
    public enum InputKind
    {
        Text,
        Numeric,
    }

    /// <summary>Keeps view models free of Page APIs for simple prompts.</summary>
    public interface IDialogService
    {
        /// <summary>Asks for a number. Returns null when cancelled or when the input isn't a positive number.</summary>
        Task<decimal?> PromptNumberAsync(string title, string message, decimal? initialValue = null, string accept = "Add");

        /// <summary>Asks for text. Returns null when cancelled or left empty.</summary>
        Task<string?> PromptTextAsync(string title, string message, string? initialValue = null, string accept = "OK", InputKind kind = InputKind.Text);

        Task<bool> ConfirmAsync(string title, string message, string accept, string cancel = "Cancel");

        Task AlertAsync(string title, string message);

        /// <summary>Lets the user pick one of <paramref name="options"/>; null if cancelled.</summary>
        Task<string?> ChooseAsync(string title, params string[] options);
    }
}
