using System.Net;
using Inventory.Api.Dtos;
using Inventory.Api.Services;
using Inventory.Api.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Inventory.Tests;

public sealed class NarrativeTests
{
    private sealed class FakeClient(
        string payload,
        HttpStatusCode status = HttpStatusCode.OK,
        bool forbidBusinessText = true) : HttpMessageHandler, IHttpClientFactory
    {
        internal int Calls { get; private set; }
        internal string? LastRequestBody { get; private set; }

        public HttpClient CreateClient(string name) => new(this, false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            if (payload == "timeout") throw new TaskCanceledException();
            var body = await request.Content!.ReadAsStringAsync(token);
            LastRequestBody = body;
            Assert.Contains("overview", body);
            if (forbidBusinessText) Assert.DoesNotContain("private", body);
            return new HttpResponseMessage(status) { Content = new StringContent(payload) };
        }
    }

    [Fact]
    public async Task OpenAi429KeepsLocalAnswerWithoutRetrying()
    {
        using var client = new FakeClient("""{"error":{"code":"rate_limit_exceeded","message":"private"}}""",
            HttpStatusCode.TooManyRequests);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Assistant:Provider"] = "OpenAI",
            ["Assistant:DailyLimit"] = "1",
            ["Assistant:OpenAI:ApiKey"] = "test",
            ["Assistant:OpenAI:Model"] = "fake",
            ["Assistant:OpenAI:NoCostAccessVerified"] = "true"
        }).Build();
        var provider = new OpenAiProvider(client, configuration, NullLogger<NarrativeProvider>.Instance);
        var service = new NarrativeService([provider], configuration, TimeProvider.System, NullLogger<NarrativeService>.Instance);
        var local = new AiAskResponse("overview", "local", "private", []);

        Assert.Same(local, await service.ExplainAsync(local, default));
        Assert.Equal(1, client.Calls);
    }

    [Theory]
    [InlineData("http://127.0.0.1:11434/v1", 1)]
    [InlineData("https://example.test/v1", 0)]
    public async Task LocalModelOnlyReceivesScopedSummariesOnLoopback(string endpoint, int expectedCalls)
    {
        using var client = new FakeClient("""{"choices":[{"message":{"content":"Stock is available."}}]}""");
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Assistant:Provider"] = "LocalLlm",
            ["Assistant:DailyLimit"] = "1",
            ["Assistant:LocalLlm:BaseUrl"] = endpoint,
            ["Assistant:LocalLlm:Model"] = "fake"
        }).Build();
        var provider = new LocalLlmProvider(client, configuration, NullLogger<NarrativeProvider>.Instance);
        var service = new NarrativeService([provider], configuration, TimeProvider.System, NullLogger<NarrativeService>.Instance);
        var local = new AiAskResponse("overview", "local", "Two items.", [new("In stock", "2", "Selected warehouse")]);

        var result = await service.ExplainAsync(local, default);

        Assert.Equal(expectedCalls, client.Calls);
        Assert.Equal(expectedCalls == 1 ? "LocalLlm" : "local", result.Source);
        Assert.Same(local.Insights, result.Insights);
        Assert.StartsWith(local.Answer, result.Answer);
    }

    [Theory]
    [InlineData("OpenAI", """{"output":[{"type":"message","content":[{"text":"Explanation"}]}]}""")]
    [InlineData("Gemini", """{"candidates":[{"content":{"parts":[{"text":"Explanation"}]}}]}""")]
    [InlineData("Grok", """{"choices":[{"message":{"content":"Explanation"}}]}""")]
    [InlineData("Gemini", "{}")]
    [InlineData("Gemini", "timeout")]
    [InlineData("OpenAI", "invalid")]
    public async Task NarrativesAreOptionalBoundedAndNeverSendBusinessValues(string name, string payload)
    {
        using var client = new FakeClient(payload);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
        configuration["Assistant:Provider"] = name;
        configuration[$"Assistant:{name}:ApiKey"] = "test";
        configuration[$"Assistant:{name}:Model"] = "fake";
        INarrativeProvider[] providers =
        [
            new GeminiProvider(client, configuration, NullLogger<NarrativeProvider>.Instance),
            new OpenAiProvider(client, configuration, NullLogger<NarrativeProvider>.Instance),
            new GrokProvider(client, configuration, NullLogger<NarrativeProvider>.Instance)
        ];
        var service = new NarrativeService(providers, configuration, TimeProvider.System, NullLogger<NarrativeService>.Instance);
        var local = new AiAskResponse("overview", "local", "private", []);
        Assert.Same(local, await service.ExplainAsync(local, default));
        Assert.Equal(0, client.Calls);
        configuration["Assistant:DailyLimit"] = "1";
        configuration[$"Assistant:{name}:NoCostAccessVerified"] = "true";
        var result = await service.ExplainAsync(local, default);
        Assert.Equal(payload.Contains("Explanation") ? name : "local", result.Source);
        Assert.Same(local, await service.ExplainAsync(local, default));
        Assert.Equal(1, client.Calls);
    }

    [Fact]
    public async Task GroqReturnsNaturalLanguageSummaryAndRespectsVerificationAndLimit()
    {
        using var client = new FakeClient(
            """{"choices":[{"message":{"content":"You have 2 pending approvals and 7 open purchase orders awaiting action."}}]}""",
            forbidBusinessText: false);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Assistant:Provider"] = "Groq",
            ["Assistant:DailyLimit"] = "2",
            ["Assistant:Groq:ApiKey"] = "test",
            ["Assistant:Groq:Model"] = "qwen/qwen3.8-27b",
            ["Assistant:Groq:NoCostAccessVerified"] = "false"
        }).Build();
        var provider = new GroqProvider(client, configuration, NullLogger<NarrativeProvider>.Instance);
        var service = new NarrativeService([provider], configuration, TimeProvider.System, NullLogger<NarrativeService>.Instance);
        var local = new AiAskResponse("overview", "local", "2 pending approvals.", []);

        Assert.Same(local, await service.ExplainAsync(local, default, "What is pending?"));
        Assert.Equal(0, client.Calls);

        configuration["Assistant:Groq:NoCostAccessVerified"] = "true";
        var result = await service.ExplainAsync(local, default, "What is pending?");
        Assert.Equal("Groq", result.Source);
        Assert.Equal("You have 2 pending approvals and 7 open purchase orders awaiting action.", result.Summary);
        Assert.Equal(1, client.Calls);
    }

    [Fact]
    public async Task LocalLlmExplainsUsingLoopbackEndpointWithoutApiKey()
    {
        using var client = new FakeClient(
            """{"choices":[{"message":{"content":"Tracks stock on hand and reorder health."}}]}""",
            forbidBusinessText: false);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Assistant:Provider"] = "LocalLlm",
            ["Assistant:DailyLimit"] = "5",
            ["Assistant:LocalLlm:BaseUrl"] = "http://localhost:11434/v1",
            ["Assistant:LocalLlm:Model"] = "qwen2.5:3b"
        }).Build();
        var provider = new LocalLlmProvider(client, configuration, NullLogger<NarrativeProvider>.Instance);
        var service = new NarrativeService([provider], configuration, TimeProvider.System, NullLogger<NarrativeService>.Instance);
        var local = new AiAskResponse("overview", "local", "private", []);

        var result = await service.ExplainAsync(local, default);
        Assert.Equal("LocalLlm", result.Source);
        Assert.Equal("Tracks stock on hand and reorder health.", result.Summary);
        Assert.Equal(local.Answer, result.Answer);
        Assert.Equal(1, client.Calls);
    }

    [Fact]
    public async Task OnlyLoopbackReceivesTheQuestionAndTable()
    {
        using var localClient = new FakeClient("""{"choices":[{"message":{"content":"The item is low."}}]}""");
        using var cloudClient = new FakeClient("""{"output":[{"type":"message","content":[{"text":"Stock is tracked."}]}]}""");
        var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Assistant:Provider"] = "LocalLlm",
            ["Assistant:DailyLimit"] = "2",
            ["Assistant:LocalLlm:Model"] = "fake",
            ["Assistant:OpenAI:Model"] = "fake",
            ["Assistant:OpenAI:ApiKey"] = "synthetic",
            ["Assistant:OpenAI:NoCostAccessVerified"] = "true"
        }).Build();
        var providers = new INarrativeProvider[]
        {
            new LocalLlmProvider(localClient, settings, NullLogger<NarrativeProvider>.Instance),
            new OpenAiProvider(cloudClient, settings, NullLogger<NarrativeProvider>.Instance)
        };
        var service = new NarrativeService(providers, settings, TimeProvider.System, NullLogger<NarrativeService>.Instance);
        var table = new AiDataTable("Stock", ["SKU", "Available"], [["SCOPE-ONLY-SKU", "2"]], "Authorized data.");
        var local = new AiAskResponse("overview", "local", "Two units available.", [], table);
        const string question = "Why is SKU-123 low?";

        var answer = await service.ExplainAsync(local, default, question);

        Assert.Equal("The item is low.", answer.Summary);
        Assert.Equal(local.Answer, answer.Answer);
        Assert.Same(table, answer.DataTable);
        Assert.Contains("SKU-123 low", localClient.LastRequestBody);
        Assert.Contains("SCOPE-ONLY-SKU", localClient.LastRequestBody);

        settings["Assistant:Provider"] = "OpenAI";
        await service.ExplainAsync(local, default, question);
        Assert.DoesNotContain("SKU-123 low", cloudClient.LastRequestBody);
        Assert.DoesNotContain("SCOPE-ONLY-SKU", cloudClient.LastRequestBody);
    }

    [Fact]
    public async Task LocalLlmRejectsNonLoopbackBaseUrl()
    {
        using var client = new FakeClient("""{"choices":[{"message":{"content":"Should not be called."}}]}""");
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Assistant:Provider"] = "LocalLlm",
            ["Assistant:DailyLimit"] = "5",
            ["Assistant:LocalLlm:BaseUrl"] = "https://example.com/v1",
            ["Assistant:LocalLlm:Model"] = "qwen2.5:3b"
        }).Build();
        var provider = new LocalLlmProvider(client, configuration, NullLogger<NarrativeProvider>.Instance);
        var service = new NarrativeService([provider], configuration, TimeProvider.System, NullLogger<NarrativeService>.Instance);
        var local = new AiAskResponse("overview", "local", "private", []);

        var result = await service.ExplainAsync(local, default);
        Assert.Same(local, result);
        Assert.Equal(0, client.Calls);
    }
}
