namespace Inventory.Api.Services.Interfaces;

/// <summary>Receives only an approved intent, never raw questions, customer records or business metrics.</summary>
internal interface INarrativeProvider
{
    string Name { get; }
    Task<string?> ExplainAsync(string intent, CancellationToken cancellationToken);
}
