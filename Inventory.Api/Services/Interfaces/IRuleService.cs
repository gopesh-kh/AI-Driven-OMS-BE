using Inventory.Api.Dtos;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Versioned business rules and approval decision workflows.</summary>
public interface IRuleService
{
    /// <summary>List rule definitions ordered by kind and latest version.</summary>
    Task<IEnumerable<RuleView>> ListRules(CancellationToken cancellationToken = default);

    /// <summary>Publish a new version of a rule, deactivating the previous active version.</summary>
    Task<Guid> PublishRule(RuleInput input, CancellationToken cancellationToken = default);

    /// <summary>Evaluate a value against the latest active rule and queue an approval if exceeded.</summary>
    Task<RuleEvaluationResult> Evaluate(
        RuleEvaluationRequest input,
        CancellationToken cancellationToken = default);

    /// <summary>List approval requests, optionally filtered by status.</summary>
    Task<IEnumerable<ApprovalView>> ListApprovals(string? status, CancellationToken cancellationToken = default);

    /// <summary>Approve or reject a pending request, verifying the expected rule version.</summary>
    Task Decide(Guid id, ApprovalDecisionInput input, CancellationToken cancellationToken = default);
}
