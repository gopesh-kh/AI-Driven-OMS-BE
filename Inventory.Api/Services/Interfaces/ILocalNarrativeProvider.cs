using Inventory.Api.Dtos;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Summarizes an already authorized result through a loopback-only model.</summary>
internal interface ILocalNarrativeProvider : INarrativeProvider
{
    Task<string?> SummarizeAsync(string? question, AiAskResponse result, CancellationToken cancellationToken);
}
