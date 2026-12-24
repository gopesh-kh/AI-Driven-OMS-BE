using Inventory.Api.Dtos;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Read-only, warehouse-scoped AI assistant backed by deterministic local fallback.</summary>
public interface IAiService
{
    /// <summary>Answer a natural-language inventory question without mutating state.</summary>
    Task<AiAskResponse> AskAsync(AiAskRequest request, CancellationToken cancellationToken = default);
}
