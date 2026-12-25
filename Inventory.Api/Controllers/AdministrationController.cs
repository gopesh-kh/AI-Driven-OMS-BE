using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Authorized administration workflows.</summary>
[ApiController]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[Authorize]
[Route(ApiConstants.AdministrationRoute)]
public sealed class AdministrationController(IAdministrationService service) : ControllerBase
{
    /// <summary>List authorized warehouse hierarchy.</summary>
    [HttpGet("sites")]
    [ProducesResponseType<IEnumerable<SiteView>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Sites(Guid? warehouseId)
    {
        var result = await service.Sites(warehouseId);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>Create a warehouse, zone or location.</summary>
    [Authorize(Roles = "Administrator")]
    [HttpPost("sites")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(SiteInput input)
    {
        var result = await service.Create(input);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, new IdentifierResponse(result.Value))
            : this.ToProblem(result.Error!);
    }

    /// <summary>Archive a leaf site without removing history.</summary>
    [Authorize(Roles = "Administrator")]
    [HttpDelete("sites/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id)
    {
        var result = await service.Archive(id);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Review account access and roles.</summary>
    [Authorize(Roles = "Administrator")]
    [HttpGet("users")]
    [ProducesResponseType<IEnumerable<UserView>>(StatusCodes.Status200OK)]
    public Task<IEnumerable<UserView>> Users() => service.Users();

    /// <summary>Change user role, warehouse assignment or status and invalidate existing sessions.</summary>
    [Authorize(Roles = "Administrator")]
    [HttpPut("users/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Assign(string id, Assignment input)
    {
        var result = await service.Assign(id, input);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }
}
