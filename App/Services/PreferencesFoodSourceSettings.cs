using ApplicationLibrary.Foods;

namespace App.Services
{
    /// <summary>Food source settings kept in the app's preferences.</summary>
    public sealed class PreferencesFoodSourceSettings : IFoodSourceSettings
    {
        private const string UsdaKey = "foodsources.usda.apikey";
        private readonly IPreferences _preferences;

        public PreferencesFoodSourceSettings(IPreferences preferences)
        {
            _preferences = preferences;
        }

        public string? UsdaApiKey
        {
            get => _preferences.Get<string?>(UsdaKey, null);
            set
            {
                if (string.IsNullOrWhiteSpace(value)) _preferences.Remove(UsdaKey);
                else _preferences.Set(UsdaKey, value.Trim());
            }
        }
    }
}
