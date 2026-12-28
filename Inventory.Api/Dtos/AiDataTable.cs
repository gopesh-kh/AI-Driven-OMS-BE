namespace Inventory.Api.Dtos;

/// <summary>Warehouse-scoped facts computed by the API for display and local summarization.</summary>
public sealed record AiDataTable(
    string Title,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<string?>> Rows,
    string Note);
