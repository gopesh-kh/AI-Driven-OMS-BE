using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Physical cycle count and variance approval workflows.</summary>
[ApiController]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[Authorize]
[Route(ApiConstants.CountsRoute)]
public sealed class CountsController(IOperationsService service) : ControllerBase
{
    /// <summary>List authorized cycle counts.</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<CycleCountView>>(StatusCodes.Status200OK)]
    public Task<IEnumerable<CycleCountView>> List(CancellationToken cancellationToken) =>
        service.ListCounts(cancellationToken);

    /// <summary>Record a physical count and compute variance.</summary>
    [HttpPost("~/" + ApiConstants.RoutePrefix + "/adjustments")]
    [HttpPost]
    [Authorize(Roles = "Administrator,WarehouseManager")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CycleCountInput input, CancellationToken cancellationToken)
    {
        var result = await service.CreateCount(input, cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, new IdentifierResponse(result.Value))
            : this.ToProblem(result.Error!);
    }

    /// <summary>Approve a pending cycle count variance.</summary>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.ApproveCount(id, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }
}
