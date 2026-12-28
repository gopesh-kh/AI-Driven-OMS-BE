using Inventory.Api.Helpers;

namespace Inventory.Tests;

public sealed class LocalDemoSeedTests
{
    [Theory]
    [InlineData(@"(localdb)\MSSQLLocalDB", "AiDrivenOmsDemoLocal", true)]
    [InlineData(@"(LOCALDB)\MSSQLLOCALDB", "aidrivenomsdemolocal", true)]
    [InlineData(@"(localdb)\MSSQLLocalDB", "AiDrivenOmsLocal", false)]
    [InlineData("sql.example.test", "AiDrivenOmsDemoLocal", false)]
    [InlineData(@"(localdb)\AnotherInstance", "AiDrivenOmsDemoLocal", false)]
    public void OnlyTheKnownLocalDemoCatalogCanBeSeeded(string source, string database, bool allowed)
    {
        Assert.Equal(allowed, LocalDemoSeed.IsDemoDatabase(source, database));
    }
}
