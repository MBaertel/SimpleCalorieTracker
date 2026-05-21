using System.Threading.RateLimiting;
using NUnit.Framework;

namespace CalorieTracker.E2E.Tests;

/// <summary>
/// Base for all live-API E2E tests. Provides a rate-limited HttpClient that is shared
/// across all tests in the fixture and disposed after the last one.
///
/// Rate limiting: <see cref="PermitsPerWindow"/> permits per <see cref="Window"/>
/// (defaults to 12 / 60 s — 3 below OpenFoodFacts' hard limit of 15 / min).
/// Tests queue inside SendAsync rather than failing fast, so no manual delays are needed.
///
/// Derived classes must NOT create their own HttpClient — always use <see cref="Http"/>.
/// </summary>
[NonParallelizable]
[Category("LiveApi")]
public abstract class LiveApiTestBase
{
    private FixedWindowRateLimiter _limiter = null!;
    private RateLimitingHandler    _handler = null!;

    protected HttpClient Http { get; private set; } = null!;

    /// <summary>Maximum requests allowed within <see cref="Window"/>.</summary>
    protected virtual int      PermitsPerWindow => 12;
    /// <summary>Rolling window for the rate limit.</summary>
    protected virtual TimeSpan Window           => TimeSpan.FromSeconds(60);

    [OneTimeSetUp]
    public void CreateHttpClient()
    {
        _limiter = new FixedWindowRateLimiter(new FixedWindowRateLimiterOptions
        {
            PermitLimit          = PermitsPerWindow,
            Window               = Window,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit           = 100,
        });
        _handler = new RateLimitingHandler(_limiter) { InnerHandler = new HttpClientHandler() };
        Http     = new HttpClient(_handler);
    }

    [OneTimeTearDown]
    public void DisposeHttpClient()
    {
        Http.Dispose();
        _handler.Dispose();
        _limiter.Dispose();
    }

    /// <summary>
    /// Skips the test (via Assert.Ignore) if <paramref name="name"/> is not set in the environment.
    /// Call this in [SetUp] for tests that require an API key.
    /// </summary>
    protected static void RequireEnvVar(string name)
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(name)))
            Assert.Ignore($"Environment variable '{name}' is not set — skipping live API test.");
    }
}