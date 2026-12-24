using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Sales order reservation, back-order and fulfillment workflows.</summary>
[ApiController]
[Authorize]
[Route(ApiConstants.OrdersRoute)]
public sealed class OrdersController(IOperationsService service) : ControllerBase
{
    /// <summary>List authorized sales orders.</summary>
    [HttpGet]
    public Task<object> List(CancellationToken cancellationToken) =>
        service.ListOrders(cancellationToken);

    /// <summary>Create a sales order.</summary>
    [HttpPost]
    [Authorize(Roles = "Administrator,SalesExecutive")]
    public async Task<IActionResult> Create(SalesOrderInput input, CancellationToken cancellationToken)
    {
        var result = await service.CreateOrder(input, cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, new { id = result.Value })
            : this.ToProblem(result.Error!);
    }

    /// <summary>Ship a reserved sales order.</summary>
    [HttpPost("{id:guid}/ship")]
    [Authorize(Roles = "Administrator,WarehouseManager,SalesExecutive")]
    public async Task<IActionResult> Ship(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.ShipOrder(id, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }
}
