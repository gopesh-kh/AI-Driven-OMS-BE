using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Versioned business rules and approval queue workflows.</summary>
[ApiController]
[Authorize]
[Route(ApiConstants.RulesRoute)]
public sealed class RulesController(IRuleService service) : ControllerBase
{
    /// <summary>List versioned business rules.</summary>
    [HttpGet]
    public Task<object> ListRules(CancellationToken cancellationToken) =>
        service.ListRules(cancellationToken);

    /// <summary>Publish a new version of a rule. Administrator access required.</summary>
    [HttpPost]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> PublishRule(
        RuleInput input,
        CancellationToken cancellationToken) =>
        StatusCode(
            StatusCodes.Status201Created,
            new { id = await service.PublishRule(input, cancellationToken) });

    /// <summary>Evaluate a value against the latest active rule version.</summary>
    [HttpPost("evaluate")]
    public Task<RuleEvaluationResult> Evaluate(
        RuleEvaluationRequest input,
        CancellationToken cancellationToken) =>
        service.Evaluate(input, cancellationToken);

    /// <summary>List approval requests, optionally filtered by status.</summary>
    [HttpGet("approvals")]
    public Task<object> ListApprovals(
        string? status,
        CancellationToken cancellationToken) =>
        service.ListApprovals(status, cancellationToken);

    /// <summary>Approve or reject a pending approval request. Administrator access required.</summary>
    [HttpPost("approvals/{id:guid}/decide")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Decide(
        Guid id,
        ApprovalDecisionInput input,
        CancellationToken cancellationToken)
    {
        await service.Decide(id, input, cancellationToken);
        return NoContent();
    }
}
