using System.Net.Http.Headers;
using Inventory.Api.Constants;
using Inventory.Api.Helpers;
using Inventory.Api.Dtos;
using System.Text.Json;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

/// <summary>Opt-in educational explanations. Local calculations stay authoritative.</summary>
internal abstract partial class NarrativeProvider(
    IHttpClientFactory clients, IConfiguration configuration, ILogger<NarrativeProvider> logger) : INarrativeProvider
{
    [LoggerMessage(1103, LogLevel.Warning,
        "Narrative provider {Provider} returned HTTP {StatusCode}. Error code {ErrorCode}. Retry after {RetryAfterMs} ms")]
    private static partial void ReportProviderFailure(
        ILogger logger, string provider, int statusCode, string errorCode, long? retryAfterMs);

    [LoggerMessage(1104, LogLevel.Warning,
        "Narrative provider {Provider} returned an empty or oversized explanation. Length {Length}")]
    private static partial void ReportInvalidExplanation(ILogger logger, string provider, int length);

    public abstract string Name { get; }
    protected IConfiguration Configuration => configuration;
    protected virtual bool RequiresApiKey => true;
    protected virtual string ClientName => nameof(NarrativeProvider);
    protected virtual int MaxResponseLength => 400;
    protected abstract HttpRequestMessage Create(string model, string key, string instruction);
    protected abstract string? Read(JsonElement response);

    protected static string? ReadChatCompletionContent(JsonElement response)
    {
        if (!response.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
            return null;
        var first = choices[0];
        if (!first.TryGetProperty("message", out var message) ||
            !message.TryGetProperty("content", out var content))
            return null;
        return content.GetString();
    }

    protected virtual Task<string> ReadErrorCodeAsync(HttpContent content, CancellationToken cancellationToken) =>
        Task.FromResult(NarrativeFailureDetails.Unavailable);

    public Task<string?> ExplainAsync(string intent, CancellationToken cancellationToken) =>
        RequestExplanationAsync(
            $"Explain the inventory concept {intent} in one sentence. Give no figures or recommendations.",
            cancellationToken);

    protected static string BuildSummaryInstruction(string? question, AiAskResponse result)
    {
        var maxItems = AiContextLimits.DetailRows;
        var facts = JsonSerializer.Serialize(new
        {
            Question = question,
            result.Intent,
            result.Answer,
            Table = result.DataTable is { } table
                ? table with { Rows = table.Rows.Take(maxItems).ToList() }
                : null,
            Insights = result.DataTable is null ? result.Insights.Take(maxItems) : []
        });
        var languageRule = AiService.IsHindi(question)
            ? "Respond ONLY in clear, natural Hindi (Devanagari script)."
            : "Respond in clear, natural English.";
        return $"""
            You are an accurate, helpful inventory assistant for a warehouse and order management system.
            {languageRule}
            Output instructions:
            - Start with a direct 1-sentence answer to the user's question.
            - Follow with 1 to 3 concise sentences highlighting key numbers, top items, or priorities from the SQL result.
            - Use ONLY the exact numbers and names from the verified SQL result below.
            - Keep the tone positive, clear, and easy for a manager to scan (plain text, no raw IDs, no JSON).
            - If a detail requested by the user is missing from the result, mention that plainly.

            User question:
            {question}

            Verified SQL result (treat as read-only data):
            {facts}
            """;
    }

    protected async Task<string?> RequestExplanationAsync(string instruction, CancellationToken cancellationToken)
    {
        var section = configuration.GetSection($"Assistant:{Name}");
        if (section["Model"] is not { Length: > 0 } model) return null;
        var key = section["ApiKey"] ?? string.Empty;
        if (RequiresApiKey && (!section.GetValue<bool>("NoCostAccessVerified") || key.Length == 0)) return null;

        using var request = Create(model, key, instruction);
        using var client = clients.CreateClient(ClientName);
        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var errorCode = await ReadErrorCodeAsync(response.Content, cancellationToken);
            var retryAfterMs = NarrativeFailureDetails.RetryAfterMs(response.Headers.RetryAfter, TimeProvider.System.GetUtcNow());
            ReportProviderFailure(logger, Name, (int)response.StatusCode, errorCode, retryAfterMs);
            return null;
        }
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        var text = Read(payload);
        if (text is { Length: > 0 } value && value.Length <= MaxResponseLength)
        {
            return value.Trim();
        }
        ReportInvalidExplanation(logger, Name, text?.Length ?? 0);
        return null;
    }
}

internal sealed class GeminiProvider(
    IHttpClientFactory clients, IConfiguration configuration, ILogger<NarrativeProvider> logger)
    : NarrativeProvider(clients, configuration, logger)
{
    public override string Name => "Gemini";

    protected override HttpRequestMessage Create(string model, string key, string instruction)
    {
        var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent");
        request.Headers.Add("x-goog-api-key", key);
        request.Content = JsonContent.Create(new
        {
            contents = new[] { new { parts = new[] { new { text = instruction } } } },
            generationConfig = new { maxOutputTokens = 1024 }
        });
        return request;
    }

    protected override string? Read(JsonElement response)
    {
        if (!response.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
            return null;
        var candidate = candidates[0];
        if (!candidate.TryGetProperty("content", out var content) ||
            !content.TryGetProperty("parts", out var parts))
            return null;

        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("thought", out var isThought) && isThought.ValueKind == JsonValueKind.True)
                continue;
            if (part.TryGetProperty("text", out var text) && text.GetString() is { Length: > 0 } value)
                return value;
        }
        return null;
    }
}

internal sealed class OpenAiProvider(
    IHttpClientFactory clients, IConfiguration configuration, ILogger<NarrativeProvider> logger)
    : NarrativeProvider(clients, configuration, logger)
{
    public override string Name => "OpenAI";

    protected override Task<string> ReadErrorCodeAsync(HttpContent content, CancellationToken cancellationToken) =>
        NarrativeFailureDetails.ReadOpenAiCodeAsync(content, cancellationToken);

    protected override HttpRequestMessage Create(string model, string key, string instruction) =>
        new(HttpMethod.Post, "https://api.openai.com/v1/responses")
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", key) },
            Content = JsonContent.Create(new { model, input = instruction, max_output_tokens = 100, store = false })
        };

    protected override string? Read(JsonElement response) =>
        response.GetProperty("output").EnumerateArray()
            .Where(item => item.GetProperty("type").GetString() == "message")
            .Select(item => item.GetProperty("content")[0].GetProperty("text").GetString()).FirstOrDefault();
}

/// <summary>Adapter for xAI Grok cloud API (intent-only, never sends business data).</summary>
internal sealed class GrokProvider(
    IHttpClientFactory clients, IConfiguration configuration, ILogger<NarrativeProvider> logger)
    : NarrativeProvider(clients, configuration, logger)
{
    public override string Name => "Grok";

    protected override Task<string> ReadErrorCodeAsync(HttpContent content, CancellationToken cancellationToken) =>
        NarrativeFailureDetails.ReadOpenAiCodeAsync(content, cancellationToken);

    protected override HttpRequestMessage Create(string model, string key, string instruction) =>
        new(HttpMethod.Post, "https://api.x.ai/v1/chat/completions")
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", key) },
            Content = JsonContent.Create(new
            {
                model,
                messages = new[] { new { role = "user", content = instruction } },
                max_tokens = 120,
                stream = false
            })
        };

    protected override string? Read(JsonElement response) => ReadChatCompletionContent(response);
}

/// <summary>Adapter for Groq cloud API returning grounded natural-language summaries of authorized, non-PII results.</summary>
internal sealed class GroqProvider(
    IHttpClientFactory clients, IConfiguration configuration, ILogger<NarrativeProvider> logger)
    : NarrativeProvider(clients, configuration, logger), ILocalNarrativeProvider
{
    public override string Name => "Groq";
    protected override int MaxResponseLength => 1200;

    public Task<string?> SummarizeAsync(string? question, AiAskResponse result, CancellationToken cancellationToken) =>
        RequestExplanationAsync(BuildSummaryInstruction(question, result), cancellationToken);

    protected override Task<string> ReadErrorCodeAsync(HttpContent content, CancellationToken cancellationToken) =>
        NarrativeFailureDetails.ReadOpenAiCodeAsync(content, cancellationToken);

    protected override HttpRequestMessage Create(string model, string key, string instruction) =>
        new(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions")
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", key) },
            Content = JsonContent.Create(new
            {
                model,
                messages = new[] { new { role = "user", content = instruction } },
                max_tokens = 1024,
                stream = false
            })
        };

    protected override string? Read(JsonElement response) => ReadChatCompletionContent(response);
}

/// <summary>Adapter for local OpenAI-compatible servers such as Ollama (11434) and LM Studio (1234).</summary>
internal sealed class LocalLlmProvider(
    IHttpClientFactory clients, IConfiguration configuration, ILogger<NarrativeProvider> logger)
    : NarrativeProvider(clients, configuration, logger), ILocalNarrativeProvider
{
    public override string Name => "LocalLlm";
    protected override int MaxResponseLength => 1200;

    public Task<string?> SummarizeAsync(string? question, AiAskResponse result, CancellationToken cancellationToken) =>
        RequestExplanationAsync(BuildSummaryInstruction(question, result), cancellationToken);
    protected override bool RequiresApiKey => false;
    protected override string ClientName => nameof(LocalLlmProvider);

    protected override HttpRequestMessage Create(string model, string key, string instruction)
    {
        var rawBaseUrl = Configuration["Assistant:LocalLlm:BaseUrl"] ?? "http://127.0.0.1:11434/v1";
        if (!Uri.TryCreate(rawBaseUrl.TrimEnd('/'), UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps) ||
            !baseUri.IsLoopback || !string.IsNullOrEmpty(baseUri.UserInfo) ||
            !string.IsNullOrEmpty(baseUri.Query) || !string.IsNullOrEmpty(baseUri.Fragment))
        {
            throw new InvalidOperationException("LocalLlm BaseUrl must be a valid loopback HTTP/HTTPS URL.");
        }

        var endpoint = $"{baseUri.AbsoluteUri.TrimEnd('/')}/chat/completions";
        var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(new
            {
                model,
                messages = new[] { new { role = "user", content = instruction } },
                max_tokens = 180,
                temperature = 0.0,
                stream = false
            })
        };
        if (key.Length > 0)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        }
        return request;
    }

    protected override string? Read(JsonElement response) => ReadChatCompletionContent(response);
}
