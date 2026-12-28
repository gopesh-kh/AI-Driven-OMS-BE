using Inventory.Api.Dtos;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

/// <inheritdoc/>
public sealed class HealthService(IHealthRepository repository) : IHealthService
{
    /// <inheritdoc/>
    public async Task<HealthResponse> CheckAsync(CancellationToken cancellationToken) =>
        new(await repository.CanConnectAsync(cancellationToken));
}
