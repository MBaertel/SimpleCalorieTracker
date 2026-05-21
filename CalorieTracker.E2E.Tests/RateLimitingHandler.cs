using System.Threading.RateLimiting;

namespace CalorieTracker.E2E.Tests;

internal sealed class RateLimitingHandler(RateLimiter limiter) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        using var lease = await limiter.AcquireAsync(permitCount: 1, ct);
        if (!lease.IsAcquired)
            throw new InvalidOperationException("Rate limit permit not acquired.");
        return await base.SendAsync(request, ct);
    }
}