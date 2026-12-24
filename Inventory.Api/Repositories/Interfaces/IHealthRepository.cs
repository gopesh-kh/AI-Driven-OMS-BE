namespace Inventory.Api.Repositories.Interfaces;

/// <summary>Checks connectivity without querying business data.</summary>
public interface IHealthRepository
{
    /// <summary>Checks connectivity without querying business data.</summary>
    /// <param name="cancellationToken">Cancels the pending probe.</param>
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}
