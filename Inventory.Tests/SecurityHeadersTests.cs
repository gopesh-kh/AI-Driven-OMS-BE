using System.Net;
using Inventory.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Inventory.Tests;

public sealed class SecurityHeadersTests
{
    [Fact]
    public async Task ApiResponsesIncludeBaselineSecurityHeaders()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Local"));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/health");
        Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.ServiceUnavailable);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal(
            "strict-origin-when-cross-origin",
            response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal(
            "same-origin",
            response.Headers.GetValues("Cross-Origin-Opener-Policy").Single());
        Assert.Equal(
            "same-origin",
            response.Headers.GetValues("Cross-Origin-Resource-Policy").Single());
        Assert.Equal(
            "none",
            response.Headers.GetValues("X-Permitted-Cross-Domain-Policies").Single());
        Assert.Contains(
            "default-src 'none'",
            response.Headers.GetValues("Content-Security-Policy").Single());
    }
}
