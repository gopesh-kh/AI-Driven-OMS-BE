using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

internal sealed class RuleService(
    IRuleRepository repository,
    Scope scope,
    TimeProvider clock) : IRuleService
{
    internal static bool ExceedsThreshold(decimal value, decimal threshold) => value > threshold;

    internal static RuleKind ParseKind(string value)
    {
        if (!Enum.TryParse<RuleKind>(value, out var kind)
            || !Enum.IsDefined(kind)
            || kind.ToString() != value)
        {
            throw new WorkflowError("Unknown rule kind.");
        }

        return kind;
    }

    public Task<IEnumerable<RuleView>> ListRules(CancellationToken cancellationToken = default) =>
        repository.ListRules(cancellationToken);

    public async Task<Guid> PublishRule(
        RuleInput input,
        CancellationToken cancellationToken = default)
    {
        var kind = ParseKind(input.Kind);
        var current = await repository.FindActiveRule(kind, cancellationToken);
        var nextVersion = (current?.RuleVersion ?? 0) + 1;
        if (current is not null)
        {
            current.Active = false;
        }

        var rule = new RuleDefinition
        {
            Kind = kind,
            RuleVersion = nextVersion,
            Threshold = decimal.Round(input.Threshold, 2),
            Unit = input.Unit.Trim(),
            Description = input.Description.Trim(),
            Active = true
        };
        repository.AddRule(rule);
        await repository.Save(cancellationToken);
        return rule.Id;
    }

    public async Task<RuleEvaluationResult> Evaluate(
        RuleEvaluationRequest input,
        CancellationToken cancellationToken = default)
    {
        var kind = ParseKind(input.Kind);
        if (input.WarehouseId.HasValue)
        {
            scope.Demand(input.WarehouseId.Value);
        }

        var rule = await repository.FindActiveRule(kind, cancellationToken)
            ?? throw new WorkflowError("No active rule configured for this kind.", StatusCodes.Status404NotFound);

        var requiresApproval = ExceedsThreshold(input.Value, rule.Threshold);
        var reason = requiresApproval
            ? $"Value {input.Value} exceeds {rule.Kind} v{rule.RuleVersion} threshold {rule.Threshold} {rule.Unit}."
            : $"Value {input.Value} is within {rule.Kind} v{rule.RuleVersion} threshold {rule.Threshold} {rule.Unit}.";

        Guid? approvalId = null;
        if (requiresApproval)
        {
            var approval = new ApprovalRequest
            {
                RuleKind = kind,
                RuleVersion = rule.RuleVersion,
                ReferenceId = input.ReferenceId,
                WarehouseId = scope.Warehouse ?? input.WarehouseId,
                Value = decimal.Round(input.Value, 2),
                Threshold = rule.Threshold,
                Status = ApprovalStatus.Pending,
                Reason = reason
            };
            repository.AddApproval(approval);
            await repository.Save(cancellationToken);
            approvalId = approval.Id;
        }

        return new RuleEvaluationResult(
            kind.ToString(),
            rule.RuleVersion,
            input.Value,
            rule.Threshold,
            requiresApproval,
            reason,
            approvalId);
    }

    public Task<IEnumerable<ApprovalView>> ListApprovals(
        string? status,
        CancellationToken cancellationToken = default)
    {
        ApprovalStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<ApprovalStatus>(status, out var parsed)
                || !Enum.IsDefined(parsed)
                || parsed.ToString() != status)
            {
                throw new WorkflowError("Unknown approval status.");
            }

            parsedStatus = parsed;
        }

        return repository.ListApprovals(parsedStatus, cancellationToken);
    }

    public async Task Decide(
        Guid id,
        ApprovalDecisionInput input,
        CancellationToken cancellationToken = default)
    {
        var approval = await repository.FindApproval(id, cancellationToken)
            ?? throw new WorkflowError("Approval request unavailable.", StatusCodes.Status404NotFound);

        if (approval.Status != ApprovalStatus.Pending)
        {
            throw new WorkflowError("Approval request already decided.", StatusCodes.Status409Conflict);
        }

        if (approval.RuleVersion != input.ExpectedRuleVersion)
        {
            throw new WorkflowError("Stale approval decision. Reload the request.", StatusCodes.Status409Conflict);
        }

        approval.Status = input.Approve ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
        approval.Reason = input.Reason.Trim();
        approval.DecidedBy = scope.Actor;
        approval.DecidedAt = clock.GetUtcNow();
        await repository.Save(cancellationToken);
    }
}
