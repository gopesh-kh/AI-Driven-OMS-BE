using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Inter-warehouse stock transfer workflows.</summary>
[ApiController]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[Authorize]
[Route(ApiConstants.TransfersRoute)]
public sealed class TransfersController(IOperationsService service) : ControllerBase
{
    /// <summary>List authorized transfers.</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<TransferView>>(StatusCodes.Status200OK)]
    public Task<IEnumerable<TransferView>> List(CancellationToken cancellationToken) =>
        service.ListTransfers(cancellationToken);

    /// <summary>Request a transfer between two different locations.</summary>
    [HttpPost]
    [Authorize(Roles = "Administrator,WarehouseManager")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(TransferInput input, CancellationToken cancellationToken)
    {
        var result = await service.CreateTransfer(input, cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, new IdentifierResponse(result.Value))
            : this.ToProblem(result.Error!);
    }

    /// <summary>Approve a requested transfer.</summary>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.ApproveTransfer(id, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Cancel a pending transfer and release its stock exactly once.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "Administrator,WarehouseManager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.CancelTransfer(id, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Dispatch an approved transfer into transit.</summary>
    [HttpPost("{id:guid}/dispatch")]
    [Authorize(Roles = "Administrator,WarehouseManager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Dispatch(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.DispatchTransfer(id, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Receive an in-transit transfer at destination.</summary>
    [HttpPost("{id:guid}/receive")]
    [Authorize(Roles = "Administrator,WarehouseManager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Receive(
        Guid id,
        ReceiveTransferInput input,
        CancellationToken cancellationToken)
    {
        var result = await service.ReceiveTransfer(id, input, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }
}
