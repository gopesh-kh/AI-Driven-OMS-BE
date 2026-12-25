using System.Text;
using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Scoped inventory valuation reports and exports.</summary>
[ApiController]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[Authorize]
[Route(ApiConstants.ReportsRoute)]
public sealed class ReportsController(IInsightsService service) : ControllerBase
{
    /// <summary>Movement, last receipt age, turnover and shipped units.</summary>
    [HttpGet("activity")]
    [ProducesResponseType<List<ActivityRow>>(StatusCodes.Status200OK)]
    public Task<List<ActivityRow>> Activity(Guid? warehouseId, [System.ComponentModel.DataAnnotations.Range(1, 365)] int days = 90,
        CancellationToken cancellationToken = default) => service.Activity(warehouseId, days, cancellationToken);

    /// <summary>Supplier fulfillment for orders sent during the reporting period.</summary>
    [HttpGet("suppliers")]
    [ProducesResponseType<List<SupplierActivity>>(StatusCodes.Status200OK)]
    public Task<List<SupplierActivity>> SupplierActivity(Guid? warehouseId, [System.ComponentModel.DataAnnotations.Range(1, 365)] int days = 90,
        CancellationToken cancellationToken = default) => service.SupplierActivity(warehouseId, days, cancellationToken);

    /// <summary>Get scoped inventory valuation report rows.</summary>
    [HttpGet("valuation")]
    [ProducesResponseType<List<ValuationReportRow>>(StatusCodes.Status200OK)]
    public Task<List<ValuationReportRow>> Valuation(Guid? warehouseId, CancellationToken cancellationToken) =>
        service.GetValuationReportAsync(warehouseId, cancellationToken);

    /// <summary>Export scoped inventory valuation report as CSV.</summary>
    [HttpGet("valuation/export")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, "text/csv")]
    public async Task<IActionResult> ExportValuationCsv(Guid? warehouseId, CancellationToken cancellationToken)
    {
        var csv = await service.ExportValuationCsvAsync(warehouseId, cancellationToken);
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", "inventory-valuation.csv");
    }
}
