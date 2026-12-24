using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Physical cycle count and variance approval workflows.</summary>
[ApiController]
[Authorize]
[Route(ApiConstants.CountsRoute)]
public sealed class CountsController(IOperationsService service) : ControllerBase
{
    /// <summary>List authorized cycle counts.</summary>
    [HttpGet]
    public Task<object> List(CancellationToken cancellationToken) =>
        service.ListCounts(cancellationToken);

    /// <summary>Record a physical count and compute variance.</summary>
    [HttpPost]
    [Authorize(Roles = "Administrator,WarehouseManager")]
    public async Task<IActionResult> Create(CycleCountInput input, CancellationToken cancellationToken)
    {
        var result = await service.CreateCount(input, cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, new { id = result.Value })
            : this.ToProblem(result.Error!);
    }

    /// <summary>Approve a pending cycle count variance.</summary>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.ApproveCount(id, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }
}
