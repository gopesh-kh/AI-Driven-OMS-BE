namespace Inventory.Api;

/// <summary>Entry point for the inventory API.</summary>
public partial class Program
{
    /// <summary>Builds the configured host and runs it until shutdown.</summary>
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        Startup.ConfigureServices(builder);
        await using var app = builder.Build();
        if(args.Contains("--init-admin"))
        { await Helpers.Bootstrap.InitializeAsync(app); return; }
        if (args.Contains("--protect-contacts"))
        {
            await using var scope = app.Services.CreateAsyncScope();
            using var audit = new Helpers.OfflineAuditScope(scope.ServiceProvider, "contact-backfill");
            await scope.ServiceProvider.GetRequiredService<Repositories.ContactMigration>().RunAsync();
            return;
        }
        Startup.Configure(app);
        await app.RunAsync();
    }
}
