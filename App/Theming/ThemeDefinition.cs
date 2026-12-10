namespace App.Theming
{
    /// <summary>
    /// A selectable theme. Each variant is a ResourceDictionary that defines the
    /// semantic colour keys listed in <see cref="ThemeKeys"/>.
    /// A theme without a separate dark variant uses the same palette in both modes.
    /// </summary>
    public sealed class ThemeDefinition
    {
        private readonly Func<ResourceDictionary> _createLight;
        private readonly Func<ResourceDictionary> _createDark;

        public ThemeDefinition(string id, string displayName, Func<ResourceDictionary> createLight, Func<ResourceDictionary>? createDark = null)
        {
            Id = id;
            DisplayName = displayName;
            _createLight = createLight;
            _createDark = createDark ?? createLight;
        }

        public string Id { get; }
        public string DisplayName { get; }

        public ResourceDictionary Create(bool dark) => dark ? _createDark() : _createLight();
    }
}
