namespace App.Theming
{
    /// <summary>
    /// Semantic colour keys every theme must define. XAML refers to them with
    /// {DynamicResource Key}; Brush properties use {DynamicResource KeyBrush},
    /// which <see cref="ThemeService"/> generates from the colours.
    /// </summary>
    public static class ThemeKeys
    {
        public const string Bg = nameof(Bg);
        public const string Surface = nameof(Surface);
        public const string Ink = nameof(Ink);
        public const string Muted = nameof(Muted);
        public const string Line = nameof(Line);
        public const string Track = nameof(Track);
        public const string Accent = nameof(Accent);
        public const string OnAccent = nameof(OnAccent);
        public const string Soft = nameof(Soft);
        public const string Protein = nameof(Protein);
        public const string Carbs = nameof(Carbs);
        public const string Fat = nameof(Fat);
        public const string Burn = nameof(Burn);
        public const string WarnBg = nameof(WarnBg);
        public const string WarnInk = nameof(WarnInk);
        public const string InfoBg = nameof(InfoBg);
        public const string InfoInk = nameof(InfoInk);
        public const string Scrim = nameof(Scrim);

        public const string BrushSuffix = "Brush";
    }
}
