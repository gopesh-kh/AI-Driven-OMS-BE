using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Reports whether the inventory API can reach its dependencies.</summary>
[ApiController]
[AllowAnonymous]
[Route(ApiConstants.HealthRoute)]
public sealed class HealthController(IHealthService service) : ControllerBase
{
    /// <summary>Check SQL Server connectivity.</summary>
    /// <remarks>Public readiness probe. No credentials or request body required.</remarks>
    /// <param name="cancellationToken">Cancels the probe when the caller disconnects.</param>
    /// <returns>The current database connectivity flag.</returns>
    /// <response code="200">The database accepted a connection.</response>
    /// <response code="503">The database is unreachable. Retry after service recovery.</response>
    /// <response code="500">Unexpected failure. Use the response trace ID for diagnosis.</response>
    [HttpGet]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    [ProducesResponseType<HealthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<HealthResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<HealthResponse>> Get(CancellationToken cancellationToken)
    {
        var response = await service.CheckAsync(cancellationToken);
        return StatusCode(response.DatabaseConnected ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable, response);
    }
}
