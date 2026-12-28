using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Read-only AI inventory assistant backed by deterministic local fallback.</summary>
[ApiController]
[Authorize]
[Route(ApiConstants.AiRoute)]
public sealed class AiController(IAiService service) : ControllerBase
{
    /// <summary>Answer a natural-language question about authorized inventory data.</summary>
    [HttpPost("ask")]
    [ProducesResponseType<AiAskResponse>(StatusCodes.Status200OK)]
    public Task<AiAskResponse> Ask(AiAskRequest request, CancellationToken cancellationToken) =>
        service.AskAsync(request, cancellationToken);
}
