using System.Net;
using Inventory.Api.Dtos;
using Inventory.Api.Services;
using Inventory.Api.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Inventory.Tests;

public sealed class NarrativeTests
{
    private sealed class FakeClient(string payload) : HttpMessageHandler, IHttpClientFactory
    {
        internal int Calls { get; private set; }

        public HttpClient CreateClient(string name) => new(this, false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            if (payload == "timeout") throw new TaskCanceledException();
            var body = await request.Content!.ReadAsStringAsync(token);
            Assert.Contains("overview", body);
            Assert.DoesNotContain("private", body);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(payload) };
        }
    }

    [Theory]
    [InlineData("OpenAI", """{"output":[{"type":"message","content":[{"text":"Explanation"}]}]}""")]
    [InlineData("Gemini", """{"candidates":[{"content":{"parts":[{"text":"Explanation"}]}}]}""")]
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
        INarrativeProvider[] providers = [new GeminiProvider(client, configuration), new OpenAiProvider(client, configuration)];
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
}
