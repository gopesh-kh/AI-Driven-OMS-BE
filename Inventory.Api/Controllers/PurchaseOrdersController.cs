using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Purchase order lifecycle, partial receipts and supplier returns.</summary>
[ApiController]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[Authorize]
[Route(ApiConstants.PurchaseOrdersRoute)]
public sealed class PurchaseOrdersController(IPurchaseOrderService service) : ControllerBase
{
    /// <summary>List authorized purchase orders.</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<PurchaseOrderView>>(StatusCodes.Status200OK)]
    public Task<IEnumerable<PurchaseOrderView>> List(CancellationToken cancellationToken) =>
        service.List(cancellationToken);

    /// <summary>Create a draft purchase order.</summary>
    [HttpPost]
    [Authorize(Roles = "Administrator,ProcurementOfficer")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        PurchaseOrderInput input,
        CancellationToken cancellationToken) =>
        StatusCode(
            StatusCodes.Status201Created,
            new IdentifierResponse(await service.Create(input, cancellationToken)));

    /// <summary>Submit a draft purchase order for approval.</summary>
    [HttpPost("{id:guid}/submit")]
    [Authorize(Roles = "Administrator,ProcurementOfficer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await service.Submit(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Approve a submitted purchase order. Administrator access required.</summary>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        await service.Approve(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Mark an approved purchase order as sent to the supplier.</summary>
    [HttpPost("{id:guid}/send")]
    [Authorize(Roles = "Administrator,ProcurementOfficer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkSent(Guid id, CancellationToken cancellationToken)
    {
        await service.MarkSent(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Post a partial or full receipt against a sent purchase order.</summary>
    [HttpPost("{id:guid}/receive")]
    [Authorize(Roles = "Administrator,WarehouseManager")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Receive(
        Guid id,
        ReceivePurchaseOrderInput input,
        CancellationToken cancellationToken) =>
        Ok(new IdentifierResponse(await service.Receive(id, input, cancellationToken)));

    /// <summary>Post a supplier return against received units.</summary>
    [HttpPost("{id:guid}/return")]
    [Authorize(Roles = "Administrator,WarehouseManager,ProcurementOfficer")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Return(
        Guid id,
        ReturnPurchaseOrderInput input,
        CancellationToken cancellationToken) =>
        Ok(new IdentifierResponse(await service.ReturnUnits(id, input, cancellationToken)));
}
