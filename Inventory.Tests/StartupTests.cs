using Inventory.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Tests;

public sealed class StartupTests
{
    [Fact]
    public void MissingConnectionIsRejected()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["ConnectionStrings:Inventory"] = "";
        Assert.Throws<ArgumentException>(() => Startup.ConfigureServices(builder));
    }

    [Fact]
    public async Task RegistersSqlServerWithConfiguredDatabase()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["ConnectionStrings:Inventory"] = "Server=localhost;Database=Fixture";
        Startup.ConfigureServices(builder);
        await using var app = builder.Build();
        using var scope = app.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<InventoryContext>().Database;
        Assert.True(database.IsSqlServer());
        Assert.Equal("Fixture", database.GetDbConnection().Database);
    }
}
