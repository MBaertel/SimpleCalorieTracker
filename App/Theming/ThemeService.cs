namespace App.Theming
{
    /// <summary>
    /// Swaps the active theme dictionary in the application's merged resources.
    /// All UI uses DynamicResource, so a swap restyles the app in place.
    /// </summary>
    public sealed class ThemeService : IThemeService
    {
        private const string ThemePreferenceKey = "theme";
        private const string AppearancePreferenceKey = "appearance";

        private readonly IPreferences _preferences;
        private Application? _application;
        private ResourceDictionary? _applied;
        private bool _applying;

        public ThemeService(IEnumerable<ThemeDefinition> themes, IPreferences preferences)
        {
            Definitions = themes.ToList();
            if (Definitions.Count == 0)
                throw new InvalidOperationException("At least one theme must be registered.");

            _preferences = preferences;
            CurrentTheme = Definitions[0];
        }

        public IReadOnlyList<ThemeDefinition> Definitions { get; }
        public ThemeDefinition CurrentTheme { get; private set; }
        public string CurrentThemeId => CurrentTheme.Id;

        /// <summary>Each theme with preview colours for the light/dark mode currently shown.</summary>
        public IReadOnlyList<ThemeSwatch> Themes
        {
            get
            {
                var dark = (_application ?? Application.Current)?.RequestedTheme == AppTheme.Dark;
                return Definitions.Select(theme =>
                {
                    var palette = theme.Create(dark);
                    return new ThemeSwatch(theme.Id, theme.DisplayName,
                        Hex(palette[ThemeKeys.Bg]), Hex(palette[ThemeKeys.Surface]), Hex(palette[ThemeKeys.Accent]));
                }).ToList();
            }
        }

        private static string Hex(object color) => ((Color)color).ToArgbHex(includeAlpha: false);
        public AppearanceMode Appearance { get; private set; }

        public event EventHandler? ThemeChanged;

        /// <summary>Applies the persisted theme. Call once, before the first window is created.</summary>
        public void Initialize(Application application)
        {
            _application = application;

            var savedTheme = _preferences.Get(ThemePreferenceKey, CurrentTheme.Id);
            CurrentTheme = Definitions.FirstOrDefault(x => x.Id == savedTheme) ?? CurrentTheme;
            Appearance = Enum.TryParse<AppearanceMode>(_preferences.Get(AppearancePreferenceKey, nameof(AppearanceMode.System)), out var mode)
                ? mode
                : AppearanceMode.System;

            application.RequestedThemeChanged += (_, _) => Apply();
            Apply();
        }

        public void SetTheme(string themeId)
        {
            var theme = Definitions.FirstOrDefault(x => x.Id == themeId)
                ?? throw new ArgumentException($"Unknown theme '{themeId}'.", nameof(themeId));

            CurrentTheme = theme;
            _preferences.Set(ThemePreferenceKey, theme.Id);
            Apply();
        }

        public void SetAppearance(AppearanceMode appearance)
        {
            Appearance = appearance;
            _preferences.Set(AppearancePreferenceKey, appearance.ToString());
            Apply();
        }

        private void Apply()
        {
            if (_application == null || _applying) return;

            try
            {
                _applying = true;

                // Setting UserAppTheme raises RequestedThemeChanged; the guard stops the re-entry.
                _application.UserAppTheme = Appearance switch
                {
                    AppearanceMode.Light => AppTheme.Light,
                    AppearanceMode.Dark => AppTheme.Dark,
                    _ => AppTheme.Unspecified
                };

                var dictionary = CurrentTheme.Create(_application.RequestedTheme == AppTheme.Dark);
                AddBrushes(dictionary);

                var merged = _application.Resources.MergedDictionaries;
                if (_applied != null)
                    merged.Remove(_applied);
                merged.Add(dictionary);
                _applied = dictionary;
            }
            finally
            {
                _applying = false;
            }

            ThemeChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Themes only define colours; Brush-typed properties need brushes, so derive one per colour.</summary>
        private static void AddBrushes(ResourceDictionary dictionary)
        {
            var colors = dictionary
                .Where(x => x.Value is Color)
                .Select(x => (x.Key, Color: (Color)x.Value))
                .ToList();

            foreach (var (key, color) in colors)
                dictionary[key + ThemeKeys.BrushSuffix] = new SolidColorBrush(color);
        }
    }
}
