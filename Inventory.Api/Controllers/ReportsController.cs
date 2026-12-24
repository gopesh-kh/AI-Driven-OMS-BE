using System.Text;
using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Scoped inventory valuation reports and exports.</summary>
[ApiController]
[Authorize]
[Route(ApiConstants.ReportsRoute)]
public sealed class ReportsController(IInsightsService service) : ControllerBase
{
    /// <summary>Get scoped inventory valuation report rows.</summary>
    [HttpGet("valuation")]
    public Task<List<ValuationReportRow>> Valuation(CancellationToken cancellationToken) =>
        service.GetValuationReportAsync(cancellationToken);

    /// <summary>Export scoped inventory valuation report as CSV.</summary>
    [HttpGet("valuation/export")]
    public async Task<IActionResult> ExportValuationCsv(CancellationToken cancellationToken)
    {
        var csv = await service.ExportValuationCsvAsync(cancellationToken);
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", "inventory-valuation.csv");
    }
}
