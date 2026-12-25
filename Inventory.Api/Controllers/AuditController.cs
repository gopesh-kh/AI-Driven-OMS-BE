using Inventory.Api.Dtos;
using Inventory.Api.Constants;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Append-only non-sensitive audit history queries.</summary>
[ApiController]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[Authorize(Roles = "Administrator,Auditor")]
[Route(ApiConstants.AuditRoute)]
public sealed class AuditController(IInsightsService service) : ControllerBase
{
    /// <summary>List latest audit history entries, optionally filtered by entity type.</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<AuditView>>(StatusCodes.Status200OK)]
    public Task<IEnumerable<AuditView>> List(string? entity, Guid? recordId, string? action, CancellationToken cancellationToken) =>
        service.ListAuditAsync(entity, recordId, action, cancellationToken);
}
