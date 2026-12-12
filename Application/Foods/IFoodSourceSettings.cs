namespace ApplicationLibrary.Foods
{
    /// <summary>User settings for the online food sources.</summary>
    public interface IFoodSourceSettings
    {
        /// <summary>
        /// The user's own api.data.gov key for USDA FoodData Central (free at https://fdc.nal.usda.gov/api-key-signup).
        /// Null or empty uses the shared demo key, which allows only about 30 requests an hour.
        /// </summary>
        string? UsdaApiKey { get; set; }
    }

    /// <summary>Settings kept in memory, for tests and tools.</summary>
    public sealed class InMemoryFoodSourceSettings : IFoodSourceSettings
    {
        public string? UsdaApiKey { get; set; }
    }

    /// <summary>The online source refused the request: too many requests, or the key isn't valid.</summary>
    public sealed class FoodSourceRefusedException : Exception
    {
        public FoodSourceRefusedException(string source, bool limitReached)
            : base(limitReached ? $"{source}: request limit reached." : $"{source}: the API key was refused.")
        {
            SourceName = source;
            LimitReached = limitReached;
        }

        public string SourceName { get; }
        public bool LimitReached { get; }
    }
}
