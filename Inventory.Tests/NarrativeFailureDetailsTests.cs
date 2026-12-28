using System.Net.Http.Headers;
using Inventory.Api.Helpers;

namespace Inventory.Tests;

public sealed class NarrativeFailureDetailsTests
{
    [Theory]
    [InlineData("""{"error":{"code":"insufficient_quota","message":"do not log"}}""", "insufficient_quota")]
    [InlineData("""{"error":{"code":"rate_limit_exceeded"}}""", "rate_limit_exceeded")]
    [InlineData("""{"error":{"code":"key-like arbitrary text"}}""", "unrecognized")]
    [InlineData("""{"error":{"code":null}}""", "unavailable")]
    [InlineData("non-JSON response", "unavailable")]
    public async Task ReadsOnlyRecognizedErrorCodes(string payload, string expected)
    {
        using var content = new StringContent(payload);
        Assert.Equal(expected, await NarrativeFailureDetails.ReadOpenAiCodeAsync(content, default));
    }

    [Fact]
    public void SupportsRetryAfterSecondsAndDateWithoutInventingAMissingDelay()
    {
        var now = DateTimeOffset.UnixEpoch;
        Assert.Equal(2_000L, NarrativeFailureDetails.RetryAfterMs(new RetryConditionHeaderValue(TimeSpan.FromSeconds(2)), now));
        Assert.Equal(4_000L, NarrativeFailureDetails.RetryAfterMs(new RetryConditionHeaderValue(now.AddSeconds(4)), now));
        Assert.Equal(0L, NarrativeFailureDetails.RetryAfterMs(new RetryConditionHeaderValue(now.AddSeconds(-1)), now));
        Assert.Null(NarrativeFailureDetails.RetryAfterMs(null, now));
    }
}
