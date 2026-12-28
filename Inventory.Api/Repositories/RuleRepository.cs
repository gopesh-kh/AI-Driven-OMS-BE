using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed class RuleRepository(
    InventoryContext context,
    IHttpContextAccessor accessor,
    Scope scope) : IRuleRepository
{
    public async Task<IEnumerable<RuleView>> ListRules(CancellationToken cancellationToken = default) =>
        await context.RuleDefinitions
            .AsNoTracking()
            .OrderBy(rule => rule.Kind)
            .ThenByDescending(rule => rule.RuleVersion)
            .Select(rule => new RuleView(
                rule.Id,
                rule.Kind.ToString(),
                rule.RuleVersion,
                rule.Threshold,
                rule.Unit,
                rule.Description,
                rule.Active,
                rule.CreatedAt,
                rule.CreatedBy))
            .ToPagedListAsync(accessor, cancellationToken);

    public async Task<IEnumerable<ApprovalView>> ListApprovals(
        ApprovalStatus? status,
        CancellationToken cancellationToken = default) =>
        await context.ApprovalRequests
            .AsNoTracking()
            .Where(item => scope.Warehouse == null || item.WarehouseId == scope.Warehouse)
            .Where(item => status == null || item.Status == status)
            .OrderByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Select(item => new ApprovalView(
                item.Id,
                item.RuleKind.ToString(),
                item.RuleVersion,
                item.ReferenceId,
                item.WarehouseId,
                item.Value,
                item.Threshold,
                item.Status.ToString(),
                item.Reason,
                item.DecidedBy,
                item.DecidedAt,
                item.CreatedAt))
            .ToPagedListAsync(accessor, cancellationToken);

    public Task<RuleDefinition?> FindActiveRule(
        RuleKind kind,
        CancellationToken cancellationToken = default) =>
        context.RuleDefinitions
            .Where(rule => rule.Kind == kind && rule.Active)
            .OrderByDescending(rule => rule.RuleVersion)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<ApprovalRequest?> FindApproval(
        Guid id,
        CancellationToken cancellationToken = default) =>
        context.ApprovalRequests.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

    public void AddRule(RuleDefinition rule) => context.Add(rule);

    public void AddApproval(ApprovalRequest request) => context.Add(request);

    public Task Save(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(
            cancellationToken == default
                ? accessor.HttpContext!.RequestAborted
                : cancellationToken);
}
