namespace App.Theming
{
    public enum AppearanceMode
    {
        System,
        Light,
        Dark
    }

    public interface IThemeService
    {
        IReadOnlyList<ThemeDefinition> Themes { get; }
        ThemeDefinition CurrentTheme { get; }
        AppearanceMode Appearance { get; }

        event EventHandler? ThemeChanged;

        /// <summary>Applies the persisted theme. Call once, before the first window is created.</summary>
        void Initialize(Application application);

        void SetTheme(string themeId);
        void SetAppearance(AppearanceMode appearance);
    }
}
