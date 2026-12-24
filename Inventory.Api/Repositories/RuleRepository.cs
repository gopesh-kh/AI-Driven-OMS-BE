using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed class RuleRepository(
    InventoryContext context,
    IHttpContextAccessor accessor) : IRuleRepository
{
    public async Task<object> ListRules(CancellationToken cancellationToken = default) =>
        await context.Set<RuleDefinition>()
            .AsNoTracking()
            .OrderBy(rule => rule.Kind)
            .ThenByDescending(rule => rule.RuleVersion)
            .Take(200)
            .Select(rule => new
            {
                rule.Id,
                Kind = rule.Kind.ToString(),
                rule.RuleVersion,
                rule.Threshold,
                rule.Unit,
                rule.Description,
                rule.Active,
                rule.CreatedAt,
                rule.CreatedBy
            })
            .ToListAsync(cancellationToken);

    public async Task<object> ListApprovals(
        ApprovalStatus? status,
        CancellationToken cancellationToken = default) =>
        await context.Set<ApprovalRequest>()
            .AsNoTracking()
            .Where(item => status == null || item.Status == status)
            .OrderByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Take(200)
            .Select(item => new
            {
                item.Id,
                RuleKind = item.RuleKind.ToString(),
                item.RuleVersion,
                item.ReferenceId,
                item.WarehouseId,
                item.Value,
                item.Threshold,
                Status = item.Status.ToString(),
                item.Reason,
                item.DecidedBy,
                item.DecidedAt,
                item.CreatedAt
            })
            .ToListAsync(cancellationToken);

    public Task<RuleDefinition?> FindActiveRule(
        RuleKind kind,
        CancellationToken cancellationToken = default) =>
        context.Set<RuleDefinition>()
            .Where(rule => rule.Kind == kind && rule.Active)
            .OrderByDescending(rule => rule.RuleVersion)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<ApprovalRequest?> FindApproval(
        Guid id,
        CancellationToken cancellationToken = default) =>
        context.Set<ApprovalRequest>().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

    public void AddRule(RuleDefinition rule) => context.Add(rule);

    public void AddApproval(ApprovalRequest request) => context.Add(request);

    public Task Save(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(
            cancellationToken == default
                ? accessor.HttpContext!.RequestAborted
                : cancellationToken);
}
