using System.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Persistence;

/// <summary>
/// Warms EF Core models and SQL Server connections in the background after startup
/// so the first user requests do not incur cold-start compilation latency.
/// </summary>
internal sealed partial class DatabaseWarmupService(
    IServiceScopeFactory scopeFactory,
    ILogger<DatabaseWarmupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var accounts = scope.ServiceProvider.GetService<AccountsContext>();
            if(accounts is not null)
            {
                _ = accounts.Model;
                await accounts.Database.CanConnectAsync(stoppingToken);
            }

            var inventory = scope.ServiceProvider.GetService<InventoryContext>();
            if(inventory is not null)
            {
                _ = inventory.Model;
                _ = await inventory.Sites.AsNoTracking().Select(site => site.Id).Take(1).ToListAsync(stoppingToken);
                var migration = scope.ServiceProvider.GetService<Repositories.ContactMigration>();
                if(migration is not null)
                {
                    await migration.RunAsync();
                }
            }

            WarmupCompleted(logger, watch.ElapsedMilliseconds);
        }
        catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested)
        {
            // Ignore cancellation triggered by normal host shutdown.
        }
        catch(Exception ex)
        {
            WarmupFailed(logger, ex.GetType().Name);
        }
    }

    [LoggerMessage(EventId = 1010, Level = LogLevel.Information, Message = "Database warmup completed in {ElapsedMs} ms")]
    private static partial void WarmupCompleted(ILogger logger, long elapsedMs);

    [LoggerMessage(EventId = 1011, Level = LogLevel.Warning, Message = "Database warmup skipped ({ErrorType})")]
    private static partial void WarmupFailed(ILogger logger, string errorType);
}
