using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

internal sealed class InventoryService(
    IInventoryRepository repository,
    Scope scope) : IInventoryService
{
    internal static void Validate(int onHand, int reserved, int delta, int held)
    {
        var nextOnHand = (long)onHand + delta;
        var nextReserved = (long)reserved + held;
        if (nextOnHand > int.MaxValue || nextReserved < 0 || nextOnHand < nextReserved)
        {
            throw new WorkflowError("Insufficient available or reserved stock.", 409);
        }
    }

    public Task<IEnumerable<BalanceView>> List(Guid? productId, DateTimeOffset? asOf, Guid? siteId) =>
        repository.ListBalances(scope.Warehouse, productId, asOf, siteId);

    public Task<IEnumerable<LedgerView>> Ledger(Guid? productId) =>
        repository.ListLedger(scope.Warehouse, productId);

    public Task<Guid> Post(string action, StockWrite input)
    {
        if (action is not ("opening" or "reserve" or "release"))
        {
            throw new WorkflowError("Unknown movement.", 404);
        }

        return repository.ExecuteAtomic(async () =>
        {
            var id = await ApplyMovement(input, action, allowReplay: true);
            await repository.Save();
            return id;
        });
    }

    public Task<Guid> Apply(StockWrite input, string action) => ApplyMovement(input, action, allowReplay: false);

    private async Task<Guid> ApplyMovement(StockWrite input, string action, bool allowReplay)
    {
        if (input.Quantity <= 0 || input.Reference == Guid.Empty)
        {
            throw new WorkflowError("Positive units and a unique reference are required.");
        }

        var site = await repository.FindSite(input.SiteId)
            ?? throw new WorkflowError("Record unavailable.", 404);
        scope.Demand(site.WarehouseId);
        _ = await repository.FindProduct(input.ProductId)
            ?? throw new WorkflowError("Record unavailable.", 404);

        var delta = action switch
        {
            "opening" or "receipt" or "customer-return" or "transfer-in" or "count-gain" => input.Quantity,
            "return" or "dispatch" or "ship" or "count-loss" => -input.Quantity,
            _ => 0
        };
        var held = action switch
        {
            "reserve" => input.Quantity,
            "release" or "dispatch" or "ship" => -input.Quantity,
            _ => 0
        };

        var previous = await repository.FindMovementByReference(input.Reference);
        if (previous is not null)
        {
            // Only a standalone movement may return its previous result. A parent document must never advance twice.
            if (!allowReplay || previous.ProductId != input.ProductId
                || previous.SiteId != input.SiteId
                || previous.Delta != delta
                || previous.Held != held
                || previous.Reason != action)
            {
                throw new WorkflowError("Reference already used.", 409);
            }

            return previous.Id;
        }

        var balance = await repository.FindBalance(input.SiteId, input.ProductId);
        if (balance is not null && action == "opening")
        {
            throw new WorkflowError("Opening balance already recorded.", 409);
        }

        if (balance is null)
        {
            balance = new Balance
            {
                WarehouseId = site.WarehouseId,
                ProductId = input.ProductId,
                SiteId = input.SiteId
            };
            repository.AddBalance(balance);
        }

        Validate(balance.OnHand, balance.Reserved, delta, held);
        balance.OnHand += delta;
        balance.Reserved += held;

        var movement = new Movement
        {
            ProductId = input.ProductId,
            WarehouseId = site.WarehouseId,
            SiteId = site.Id,
            Reason = action,
            Reference = input.Reference,
            Delta = delta,
            Held = held
        };
        repository.AddMovement(movement);
        return movement.Id;
    }
}
