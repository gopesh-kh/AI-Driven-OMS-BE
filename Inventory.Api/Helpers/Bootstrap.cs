using Inventory.Api.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace Inventory.Api.Helpers;

internal static class Bootstrap
{
    internal static async Task InitializeAsync(WebApplication app)
    {
        if(!app.Environment.IsEnvironment("Local"))
            throw new InvalidOperationException("Local bootstrap only.");
        using var scope = app.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Account>>();
        if(await users.Users.AnyAsync())
            throw new InvalidOperationException("Identity store already initialized.");
        var password = Console.ReadLine();
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        var result = await users.CreateAsync(new Account
        {
            UserName = "admin",
            Email = app.Configuration["Identity:BootstrapEmail"] ?? throw new InvalidOperationException("Configure Identity:BootstrapEmail."),
            Access = AccessRole.Administrator
        }, password);
        if(!result.Succeeded)
            throw new InvalidOperationException("Admin creation failed. Check password requirements.");
    }
}
