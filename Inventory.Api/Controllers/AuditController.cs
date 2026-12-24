using Inventory.Api.Constants;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Append-only non-sensitive audit history queries.</summary>
[ApiController]
[Authorize(Roles = "Administrator,Auditor")]
[Route(ApiConstants.AuditRoute)]
public sealed class AuditController(IInsightsService service) : ControllerBase
{
    /// <summary>List latest audit history entries, optionally filtered by entity type.</summary>
    [HttpGet]
    public Task<object> List(string? entity, CancellationToken cancellationToken) =>
        service.ListAuditAsync(entity, cancellationToken);
}
