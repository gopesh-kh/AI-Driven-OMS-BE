using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Dtos;

/// <summary>Creates a new versioned business rule.</summary>
public sealed record RuleInput(
    [Required, MaxLength(64)] string Kind,
    [Range(0, 999999999.99)] decimal Threshold,
    [Required, MinLength(1), MaxLength(32)] string Unit,
    [Required, MinLength(1), MaxLength(200)] string Description);

/// <summary>Evaluates a value against the latest active version of a rule.</summary>
public sealed record RuleEvaluationRequest(
    [Required, MaxLength(64)] string Kind,
    [Range(0, 999999999.99)] decimal Value,
    Guid ReferenceId,
    Guid? WarehouseId);

/// <summary>Outcome of evaluating a value against the active rule threshold.</summary>
public sealed record RuleEvaluationResult(
    string Kind,
    int RuleVersion,
    decimal Value,
    decimal Threshold,
    bool RequiresApproval,
    string Reason,
    Guid? ApprovalRequestId);

/// <summary>Administrator decision on a pending approval request.</summary>
public sealed record ApprovalDecisionInput(
    bool Approve,
    [Required, MinLength(1), MaxLength(200)] string Reason,
    [Range(1, int.MaxValue)] int ExpectedRuleVersion);
