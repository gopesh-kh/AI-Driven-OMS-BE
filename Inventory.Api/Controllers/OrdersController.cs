using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Sales order reservation, back-order and fulfillment workflows.</summary>
[ApiController]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[Authorize]
[Route(ApiConstants.OrdersRoute)]
public sealed class OrdersController(IOperationsService service) : ControllerBase
{
    /// <summary>List authorized sales orders.</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<SalesOrderView>>(StatusCodes.Status200OK)]
    public Task<IEnumerable<SalesOrderView>> List(CancellationToken cancellationToken) =>
        service.ListOrders(cancellationToken);

    /// <summary>Create a sales order.</summary>
    [HttpPost]
    [Authorize(Roles = "Administrator,SalesExecutive")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(SalesOrderInput input, CancellationToken cancellationToken)
    {
        var result = await service.CreateOrder(input, cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, new IdentifierResponse(result.Value))
            : this.ToProblem(result.Error!);
    }

    /// <summary>Reserve a replenished backorder.</summary>
    [HttpPost("{id:guid}/allocate")]
    [Authorize(Roles = "Administrator,WarehouseManager,SalesExecutive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Allocate(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.ChangeOrder(id, OrderAction.Allocate, null, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Cancel unshipped quantities.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "Administrator,SalesExecutive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.ChangeOrder(id, OrderAction.Cancel, null, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Ship part of a reservation.</summary>
    [HttpPost("{id:guid}/dispatch")]
    [Authorize(Roles = "Administrator,WarehouseManager,SalesExecutive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Dispatch(Guid id, OrderMovement input, CancellationToken cancellationToken)
    {
        var result = await service.ChangeOrder(id, OrderAction.Dispatch, input, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Return previously shipped items.</summary>
    [HttpPost("{id:guid}/return")]
    [Authorize(Roles = "Administrator,WarehouseManager,SalesExecutive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Return(Guid id, OrderMovement input, CancellationToken cancellationToken)
    {
        var result = await service.ChangeOrder(id, OrderAction.Return, input, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Pick reserved order units.</summary>
    [HttpPost("{id:guid}/pick")]
    [Authorize(Roles = "Administrator,WarehouseManager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Pick(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.ChangeOrder(id, OrderAction.Pick, null, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Pack reserved order units.</summary>
    [HttpPost("{id:guid}/pack")]
    [Authorize(Roles = "Administrator,WarehouseManager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Pack(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.ChangeOrder(id, OrderAction.Pack, null, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Record returned units unsuitable for restocking.</summary>
    [HttpPost("{id:guid}/writeoff")]
    [Authorize(Roles = "Administrator,WarehouseManager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> WriteOff(Guid id, OrderMovement input, CancellationToken cancellationToken)
    {
        var result = await service.ChangeOrder(id, OrderAction.WriteOff, input, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Ship a reserved sales order.</summary>
    [HttpPost("{id:guid}/ship")]
    [Authorize(Roles = "Administrator,WarehouseManager,SalesExecutive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Ship(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.ChangeOrder(id, OrderAction.Ship, null, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }
}
