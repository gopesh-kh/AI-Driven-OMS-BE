using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

/// <summary>Limits optional explanations per process. Never switches providers after a failure.</summary>
internal sealed partial class NarrativeService(IEnumerable<INarrativeProvider> providers, IConfiguration configuration,
    TimeProvider clock, ILogger<NarrativeService> logger)
{
    [LoggerMessage(1102, LogLevel.Warning, "Explanation unavailable for {Provider} ({FailureType})")]
    private static partial void Unavailable(ILogger logger, string provider, string failureType);

    private readonly Lock gate = new();
    private DateOnly day;
    private int requests;

    private bool TryReserve()
    {
        lock (gate)
        {
            var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
            if (day != today) { day = today; requests = 0; }
            if (requests >= configuration.GetValue<int>("Assistant:DailyLimit")) return false;
            requests++;
            return true;
        }
    }

    internal async Task<AiAskResponse> ExplainAsync(AiAskResponse local, CancellationToken cancellationToken)
    {
        var provider = providers.FirstOrDefault(item => item.Name == configuration["Assistant:Provider"]);
        if (provider is null || local.Intent == "mutation-rejected" || !TryReserve()) return local;
        try
        {
            var text = await provider.ExplainAsync(local.Intent, cancellationToken);
            if (!string.IsNullOrWhiteSpace(text))
                return local with { Source = provider.Name, Answer = $"{local.Answer} {text}" };
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested &&
            error is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or
                KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException or FormatException)
        {
            Unavailable(logger, provider.Name, error.GetType().Name);
        }
        return local;
    }
}
