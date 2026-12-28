using Inventory.Api.Dtos;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Builds a readiness result without exposing database details.</summary>
public interface IHealthService
{
    /// <summary>Builds a readiness result without exposing database details.</summary>
    /// <param name="cancellationToken">Cancels the pending probe.</param>
    Task<HealthResponse> CheckAsync(CancellationToken cancellationToken);
}
