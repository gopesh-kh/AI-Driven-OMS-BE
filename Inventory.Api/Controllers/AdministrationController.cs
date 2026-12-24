using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Authorized administration workflows.</summary>
[ApiController]
[Authorize]
[Route(ApiConstants.AdministrationRoute)]
public sealed class AdministrationController(IAdministrationService service) : ControllerBase
{
    /// <summary>List authorized warehouse hierarchy.</summary>
    [HttpGet("sites")]
    public Task<object> Sites(Guid? warehouseId) => service.Sites(warehouseId);

    /// <summary>Create a warehouse, zone or location.</summary>
    [Authorize(Roles = "Administrator")]
    [HttpPost("sites")]
    public async Task<IActionResult> Create(SiteInput input) =>
        StatusCode(StatusCodes.Status201Created, new { id = await service.Create(input) });

    /// <summary>Archive a leaf site without removing history.</summary>
    [Authorize(Roles = "Administrator")]
    [HttpDelete("sites/{id:guid}")]
    public async Task<IActionResult> Archive(Guid id)
    {
        await service.Archive(id);
        return NoContent();
    }

    /// <summary>Review account access and roles.</summary>
    [Authorize(Roles = "Administrator")]
    [HttpGet("users")]
    public Task<object> Users() => service.Users();

    /// <summary>Change user role, warehouse assignment or status and invalidate existing sessions.</summary>
    [Authorize(Roles = "Administrator")]
    [HttpPut("users/{id}")]
    public async Task<IActionResult> Assign(string id, Assignment input)
    {
        await service.Assign(id, input);
        return NoContent();
    }
}
