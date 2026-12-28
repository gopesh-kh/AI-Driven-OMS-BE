using System.Net.Http.Headers;
using System.Text.Json;

namespace Inventory.Api.Helpers;

/// <summary>Extracts only allowlisted failure metadata from provider responses.</summary>
internal static class NarrativeFailureDetails
{
    internal const string Unavailable = "unavailable";
    private const string Unrecognized = "unrecognized";

    internal static long? RetryAfterMs(RetryConditionHeaderValue? retryAfter, DateTimeOffset now)
    {
        TimeSpan? delay = retryAfter?.Delta;
        if (delay is null && retryAfter?.Date is { } date) delay = date - now;
        return delay is { } value ? (long)Math.Ceiling(Math.Max(0, value.TotalMilliseconds)) : null;
    }

    internal static async Task<string> ReadOpenAiCodeAsync(HttpContent content, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await content.ReadAsStreamAsync(cancellationToken);
            using var body = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            if (body.RootElement.ValueKind != JsonValueKind.Object ||
                !body.RootElement.TryGetProperty("error", out var error) ||
                error.ValueKind != JsonValueKind.Object ||
                !error.TryGetProperty("code", out var code) ||
                code.ValueKind != JsonValueKind.String)
            {
                return Unavailable;
            }

            return code.GetString() switch
            {
                "rate_limit_exceeded" => "rate_limit_exceeded",
                "slow_down" => "slow_down",
                "flex_unavailable" => "flex_unavailable",
                "insufficient_quota" => "insufficient_quota",
                "billing_not_active" => "billing_not_active",
                "billing_hard_limit_reached" => "billing_hard_limit_reached",
                "credit_balance_exhausted" => "credit_balance_exhausted",
                "api_key_spend_limit_exceeded" => "api_key_spend_limit_exceeded",
                "invalid_api_key" => "invalid_api_key",
                "model_not_found" => "model_not_found",
                "invalid_request_error" => "invalid_request_error",
                _ => Unrecognized
            };
        }
        catch (Exception error) when (error is JsonException or IOException)
        {
            return Unavailable;
        }
    }
}
