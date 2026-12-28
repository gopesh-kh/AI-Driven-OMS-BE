using System.Text.Json;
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

    internal async Task<AiAskResponse> ExplainAsync(AiAskResponse local, CancellationToken cancellationToken, string? question = null)
    {
        var provider = providers.FirstOrDefault(item => item.Name == configuration["Assistant:Provider"]);
        if (provider is null || local.Intent is "mutation-rejected" or AiService.OutOfScopeIntent)
            return local;
        if (provider is ILocalNarrativeProvider && local.DataTable is { Rows.Count: 0 })
            return local;
        if (!TryReserve()) return local;
        try
        {
            var text = provider is ILocalNarrativeProvider localProvider
                ? await localProvider.SummarizeAsync(question, local, cancellationToken)
                : await provider.ExplainAsync(local.Intent, cancellationToken);
            if (!string.IsNullOrWhiteSpace(text))
                return provider is ILocalNarrativeProvider
                    ? local with { Source = provider.Name, Summary = text }
                    : local with { Source = provider.Name, Answer = $"{local.Answer} {text}" };
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested &&
            error is HttpRequestException or OperationCanceledException or JsonException or
                KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException or FormatException)
        {
            Unavailable(logger, provider.Name, error.GetType().Name);
        }
        return local;
    }
}
