using System.Net;
using System.Net.Http.Headers;
using SecRandom.Services.Verification;

namespace SecRandom.Core.Tests;

/// <summary>
///     The witness protects its signing endpoint with a rate limit, so the client has to read the window the
///     service asks for instead of treating a 429 as a failed proof.
/// </summary>
public sealed class WitnessRateLimitTests
{
    [Fact]
    public void ReadsTheRetryAfterHeaderDelta()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(42));

        Assert.Equal(TimeSpan.FromSeconds(42), WitnessClient.ReadRetryAfter(response, "{}"));
    }

    [Fact]
    public void FallsBackToTheBodyMillisecondWindow()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);

        Assert.Equal(
            TimeSpan.FromSeconds(3),
            WitnessClient.ReadRetryAfter(response, """{"retry_after_ms":3000}"""));
    }

    [Fact]
    public void IgnoresAnUnusableBodyWindow()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);

        Assert.Null(WitnessClient.ReadRetryAfter(response, """{"error":"invalid_request"}"""));
    }
}
