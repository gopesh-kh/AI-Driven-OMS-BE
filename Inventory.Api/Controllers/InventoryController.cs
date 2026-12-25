using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Authorized inventory workflows.</summary>
[ApiController]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[Authorize]
[Route(ApiConstants.InventoryRoute)]
public sealed class InventoryController(IInventoryService service) : ControllerBase
{
    /// <summary>Available units grouped by site and product, optionally at a UTC instant.</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<BalanceView>>(StatusCodes.Status200OK)]
    public Task<IEnumerable<BalanceView>> List(Guid? productId, DateTimeOffset? asOf) =>
        service.List(productId, asOf);

    /// <summary>Latest authorized ledger movements.</summary>
    [HttpGet("ledger")]
    [ProducesResponseType<IEnumerable<LedgerView>>(StatusCodes.Status200OK)]
    public Task<IEnumerable<LedgerView>> Ledger(Guid? productId) =>
        service.Ledger(productId);

    /// <summary>Post opening, reserve or release with a unique request reference.</summary>
    [HttpPost("{actionName}")]
    [Authorize(Roles = "Administrator,WarehouseManager")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Post(string actionName, StockWrite input) =>
        Ok(new IdentifierResponse(await service.Post(actionName, input)));
}
