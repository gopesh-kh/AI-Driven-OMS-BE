using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Versioned business rules and approval queue workflows.</summary>
[ApiController]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[Authorize]
[Route(ApiConstants.RulesRoute)]
public sealed class RulesController(IRuleService service) : ControllerBase
{
    /// <summary>List versioned business rules.</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<RuleView>>(StatusCodes.Status200OK)]
    public Task<IEnumerable<RuleView>> ListRules(CancellationToken cancellationToken) =>
        service.ListRules(cancellationToken);

    /// <summary>Publish a new version of a rule. Administrator access required.</summary>
    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> PublishRule(
        RuleInput input,
        CancellationToken cancellationToken) =>
        StatusCode(
            StatusCodes.Status201Created,
            new IdentifierResponse(await service.PublishRule(input, cancellationToken)));

    /// <summary>Evaluate a value against the latest active rule version.</summary>
    [HttpPost("evaluate")]
    [ProducesResponseType<RuleEvaluationResult>(StatusCodes.Status200OK)]
    public Task<RuleEvaluationResult> Evaluate(
        RuleEvaluationRequest input,
        CancellationToken cancellationToken) =>
        service.Evaluate(input, cancellationToken);

    /// <summary>List approval requests, optionally filtered by status.</summary>
    [HttpGet("approvals")]
    [ProducesResponseType<IEnumerable<ApprovalView>>(StatusCodes.Status200OK)]
    public Task<IEnumerable<ApprovalView>> ListApprovals(
        string? status,
        CancellationToken cancellationToken) =>
        service.ListApprovals(status, cancellationToken);

    /// <summary>Approve or reject a pending approval request. Administrator access required.</summary>
    [HttpPost("approvals/{id:guid}/decide")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Decide(
        Guid id,
        ApprovalDecisionInput input,
        CancellationToken cancellationToken)
    {
        await service.Decide(id, input, cancellationToken);
        return NoContent();
    }
}
