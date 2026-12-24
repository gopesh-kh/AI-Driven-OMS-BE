using System.Net;
using System.Net.Http.Json;
using Inventory.Api;
using Inventory.Api.Dtos;
using Inventory.Api.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Tests;

public sealed class IdentityTests
{
    [Fact]
    public async Task SignUpLoginForgotResetAndSessionRotationWork()
    {
        var connection =
            $"Server=(localdb)\\MSSQLLocalDB;Database=OmsTest{Guid.NewGuid():N};Integrated Security=True;TrustServerCertificate=True";
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Local").UseSetting("ConnectionStrings:Accounts", connection));
        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AccountsContext>();
        Assert.Equal(
            new SqlConnectionStringBuilder(connection).InitialCatalog,
            database.Database.GetDbConnection().Database);
        await database.Database.MigrateAsync();

        var root = "/api/v1/auth/";
        var username = "newuser";
        var email = "newuser@example.test";
        var password = Guid.NewGuid().ToString("N") + "!Qa1";
        var nextPassword = Guid.NewGuid().ToString("N") + "!Qb2";

        var signUp = await client.PostAsJsonAsync(root + "register", new { username, email, password });
        Assert.Equal(HttpStatusCode.NoContent, signUp.StatusCode);

        var duplicateSignUp = await client.PostAsJsonAsync(root + "register", new { username, email, password });
        Assert.Equal(HttpStatusCode.Conflict, duplicateSignUp.StatusCode);

        var weakPasswordSignUp = await client.PostAsJsonAsync(
            root + "register",
            new { username = "shortpass", email = "short@example.test", password = "Short@123" });
        Assert.Equal(HttpStatusCode.BadRequest, weakPasswordSignUp.StatusCode);
        var weakPasswordBody = await weakPasswordSignUp.Content.ReadAsStringAsync();
        Assert.Contains("12", weakPasswordBody);

        var login = await client.PostAsJsonAsync(root + "login", new { username, password });
        login.EnsureSuccessStatusCode();
        var session = await login.Content.ReadFromJsonAsync<SessionInfo>();
        Assert.Equal("Auditor", session!.Role);

        client.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.GetAsync("/api/v1/administration/users")).StatusCode);

        client.DefaultRequestHeaders.Add(
            "Cookie",
            login.Headers.GetValues("Set-Cookie").First().Split(';')[0]);
        var refresh = await client.PostAsync(root + "refresh", null);
        refresh.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync(root + "refresh", null)).StatusCode);

        var forgot = await client.PostAsJsonAsync(root + "forgot-password", new { email });
        forgot.EnsureSuccessStatusCode();
        var forgotBody = await forgot.Content.ReadFromJsonAsync<ForgotPasswordResponse>();
        Assert.False(string.IsNullOrWhiteSpace(forgotBody!.ResetToken));

        var reset = await client.PostAsJsonAsync(
            root + "reset-password",
            new { email, token = forgotBody.ResetToken, newPassword = nextPassword });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync(root + "login", new { username, password })).StatusCode);

        var secondLogin = await client.PostAsJsonAsync(root + "login", new { username, password = nextPassword });
        secondLogin.EnsureSuccessStatusCode();

        client.DefaultRequestHeaders.Remove("Cookie");
        client.DefaultRequestHeaders.Add(
            "Cookie",
            secondLogin.Headers.GetValues("Set-Cookie").First().Split(';')[0]);
        (await client.PostAsync(root + "logout", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync(root + "refresh", null)).StatusCode);
    }
}
