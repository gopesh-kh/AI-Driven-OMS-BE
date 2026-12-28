using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Dtos;

/// <summary>Natural-language read-only question for the inventory AI assistant.</summary>
public sealed record AiAskRequest(
    [Required, MinLength(2), MaxLength(400)] string Question, Guid? WarehouseId = null, [Range(1, 28)] int HorizonDays = 7);

/// <summary>Structured metric item returned with an AI narrative.</summary>
public sealed record AiInsightItem(string Label, string Value, string Detail, decimal? BacktestErrorUnits = null);

/// <summary>Read-only response from the inventory AI assistant.</summary>
public sealed record AiAskResponse(
    string Intent,
    string Source,
    string Answer,
    IReadOnlyList<AiInsightItem> Insights,
    AiDataTable? DataTable = null,
    string? Summary = null);
