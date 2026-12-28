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
        if (args.Contains(Helpers.LocalDemoSeed.Command))
        {
            await Helpers.LocalDemoSeed.RunAsync(app);
            return;
        }

        Startup.Configure(app);
        await app.RunAsync();
    }
}
