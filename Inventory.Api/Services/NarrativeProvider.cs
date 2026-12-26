using System.Net.Http.Headers;
using System.Text.Json;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

/// <summary>Opt-in educational explanations. Local calculations stay authoritative.</summary>
internal abstract class NarrativeProvider(IHttpClientFactory clients, IConfiguration configuration) : INarrativeProvider
{
    public abstract string Name { get; }
    protected abstract HttpRequestMessage Create(string model, string key, string instruction);
    protected abstract string? Read(JsonElement response);

    public async Task<string?> ExplainAsync(string intent, CancellationToken cancellationToken)
    {
        var section = configuration.GetSection($"Assistant:{Name}");
        if (!section.GetValue<bool>("NoCostAccessVerified") || section["Model"] is not { Length: > 0 } model ||
            section["ApiKey"] is not { Length: > 0 } key) return null;

        using var request = Create(model, key, $"Explain the inventory concept {intent} in one sentence. Give no figures or recommendations.");
        using var client = clients.CreateClient(nameof(NarrativeProvider));
        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine($"WARN: NarrativeProvider {Name} returned HTTP {(int)response.StatusCode} ({response.StatusCode})");
            return null;
        }
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        var text = Read(payload);
        if (text is { Length: > 0 and <= 400 })
        {
            return text.Trim();
        }
        Console.WriteLine($"WARN: NarrativeProvider {Name} returned empty or oversized text (length={text?.Length ?? 0})");
        return null;
    }
}

internal sealed class GeminiProvider(IHttpClientFactory clients, IConfiguration configuration)
    : NarrativeProvider(clients, configuration)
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

internal sealed class OpenAiProvider(IHttpClientFactory clients, IConfiguration configuration)
    : NarrativeProvider(clients, configuration)
{
    public override string Name => "OpenAI";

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
