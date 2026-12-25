using Microsoft.EntityFrameworkCore;

namespace Inventory.Tests;

/// <summary>Owns only the unique LocalDB database whose connection it generates.</summary>
internal sealed class TestDatabase : IAsyncDisposable
{
    private readonly string catalog;

    internal TestDatabase(string prefix)
    {
        if (prefix is not ("OmsTest" or "OmsTestStock" or "OmsTestIdentity"))
            throw new ArgumentOutOfRangeException(nameof(prefix));
        catalog = $"{prefix}{Guid.NewGuid():N}";
    }

    internal string Connection =>
        $@"Server=(localdb)\MSSQLLocalDB;Database={catalog};Integrated Security=True;TrustServerCertificate=True;Connect Timeout=90";

    internal async Task InitializeAsync(DbContext context)
    {
        var connection = context.Database.GetDbConnection();
        Assert.Equal(catalog, connection.Database);
        Assert.Equal(@"(localdb)\MSSQLLocalDB", connection.DataSource, ignoreCase: true);
        context.Database.SetCommandTimeout(120);
        await context.Database.MigrateAsync();
    }

    public async ValueTask DisposeAsync()
    {
        var options = new DbContextOptionsBuilder().UseSqlServer(Connection).Options;
        await using var cleanup = new DbContext(options);
        cleanup.Database.SetCommandTimeout(120);
        await cleanup.Database.EnsureDeletedAsync();
    }
}
