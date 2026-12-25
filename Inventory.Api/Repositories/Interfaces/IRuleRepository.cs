using Inventory.Api.Dtos;
using Inventory.Api.Persistence;

namespace Inventory.Api.Repositories.Interfaces;

internal interface IRuleRepository
{
    Task<IEnumerable<RuleView>> ListRules(CancellationToken cancellationToken = default);
    Task<IEnumerable<ApprovalView>> ListApprovals(ApprovalStatus? status, CancellationToken cancellationToken = default);
    Task<RuleDefinition?> FindActiveRule(RuleKind kind, CancellationToken cancellationToken = default);
    Task<ApprovalRequest?> FindApproval(Guid id, CancellationToken cancellationToken = default);
    void AddRule(RuleDefinition rule);
    void AddApproval(ApprovalRequest request);
    Task Save(CancellationToken cancellationToken = default);
}
