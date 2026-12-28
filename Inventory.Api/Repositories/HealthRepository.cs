using Inventory.Api.Repositories.Interfaces;

namespace Inventory.Api.Repositories;

/// <inheritdoc/>
public sealed class HealthRepository(InventoryContext context) : IHealthRepository
{
    /// <inheritdoc/>
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        context.Database.CanConnectAsync(cancellationToken);
}
