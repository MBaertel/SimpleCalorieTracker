namespace Presentation.Theming
{
    public enum AppearanceMode
    {
        System,
        Light,
        Dark
    }

    /// <summary>A selectable theme with preview colours (hex, e.g. "#1E7A4F") for the current light/dark mode.</summary>
    public sealed record ThemeSwatch(string Id, string Name, string Background, string Surface, string Accent);

    public interface IThemeService
    {
        /// <summary>The themes, with preview colours for the mode currently shown.</summary>
        IReadOnlyList<ThemeSwatch> Themes { get; }
        string CurrentThemeId { get; }
        AppearanceMode Appearance { get; }

        event EventHandler? ThemeChanged;

        void SetTheme(string themeId);
        void SetAppearance(AppearanceMode appearance);
    }
}
