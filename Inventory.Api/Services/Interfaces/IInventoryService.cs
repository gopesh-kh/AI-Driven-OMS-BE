using Inventory.Api.Dtos;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Authorized inventory balance, ledger and movement workflows.</summary>
public interface IInventoryService
{
    /// <summary>List stock balances grouped by site and product.</summary>
    Task<IEnumerable<BalanceView>> List(Guid? productId, DateTimeOffset? asOf, Guid? siteId = null);

    /// <summary>List latest ledger movements.</summary>
    Task<IEnumerable<LedgerView>> Ledger(Guid? productId);

    /// <summary>Post a stock movement action with an idempotency reference.</summary>
    Task<Guid> Post(string action, StockWrite input);

    /// <summary>Apply a stock movement within an active transaction.</summary>
    Task<Guid> Apply(StockWrite input, string action);
}
