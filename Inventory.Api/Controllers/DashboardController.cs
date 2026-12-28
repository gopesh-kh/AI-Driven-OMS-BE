using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Scoped dashboard aggregate metrics.</summary>
[ApiController]
[Authorize]
[Route(ApiConstants.DashboardRoute)]
public sealed class DashboardController(IInsightsService service) : ControllerBase
{
    /// <summary>Retrieve scoped inventory and operations summary metrics.</summary>
    [HttpGet]
    [ProducesResponseType<DashboardSummary>(StatusCodes.Status200OK)]
    public Task<DashboardSummary> Get(CancellationToken cancellationToken) =>
        service.GetDashboardAsync(cancellationToken);
}
