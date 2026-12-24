using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Authorized inventory workflows.</summary>
[ApiController]
[Authorize]
[Route(ApiConstants.InventoryRoute)]
public sealed class InventoryController(IInventoryService service) : ControllerBase
{
    /// <summary>Available units grouped by site and product, optionally at a UTC instant.</summary>
    [HttpGet]
    public Task<object> List(Guid? productId, DateTimeOffset? asOf) =>
        service.List(productId, asOf);

    /// <summary>Latest authorized ledger movements.</summary>
    [HttpGet("ledger")]
    public Task<object> Ledger(Guid? productId) =>
        service.Ledger(productId);

    /// <summary>Post opening, reserve or release with a unique request reference.</summary>
    [HttpPost("{actionName}")]
    [Authorize(Roles = "Administrator,WarehouseManager")]
    public async Task<IActionResult> Post(string actionName, StockWrite input) =>
        Ok(new { id = await service.Post(actionName, input) });
}
