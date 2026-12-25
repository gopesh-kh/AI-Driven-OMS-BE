using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

internal sealed class OperationsService(
    IOperationsRepository repository,
    IInventoryService inventory,
    Scope scope) : IOperationsService
{
    internal static bool IsSameSite(Guid sourceId, Guid destinationId) => sourceId == destinationId;

    internal static int ComputeDiscrepancy(int dispatched, int received) =>
        Math.Max(0, dispatched - received);

    internal static bool ExceedsCreditLimit(decimal orderTotal, decimal creditLimit) =>
        orderTotal > creditLimit;

    internal static int ComputeVariance(int snapshot, int counted) => counted - snapshot;

    public Task<IEnumerable<TransferView>> ListTransfers(CancellationToken cancellationToken = default) =>
        repository.ListTransfers(scope.Warehouse, cancellationToken);

    public async Task<Result<Guid>> CreateTransfer(
        TransferInput input,
        CancellationToken cancellationToken = default)
    {
        if (IsSameSite(input.SourceSiteId, input.DestinationSiteId))
        {
            return Result.Fail<Guid>("Source and destination sites must differ.");
        }

        if (input.Reference == Guid.Empty)
        {
            return Result.Fail<Guid>("A unique request reference is required.");
        }

        if (await repository.TransferReferenceExists(input.Reference, cancellationToken))
        {
            return Result.Fail<Guid>("Duplicate transfer reference.", StatusCodes.Status409Conflict);
        }

        var source = await repository.FindSite(input.SourceSiteId, cancellationToken);
        var destination = await repository.FindSite(input.DestinationSiteId, cancellationToken);
        if (source is null || destination is null)
        {
            return Result.Fail<Guid>("Site unavailable.", StatusCodes.Status404NotFound);
        }

        if (scope.Warehouse is { } assigned && assigned != source.WarehouseId)
        {
            return Result.Fail<Guid>("Warehouse access denied.", StatusCodes.Status403Forbidden);
        }

        var product = await repository.FindProduct(input.ProductId, cancellationToken);
        if (product is null)
        {
            return Result.Fail<Guid>("Product unavailable.", StatusCodes.Status404NotFound);
        }

        var transfer = new TransferOrder
        {
            ProductId = input.ProductId,
            SourceSiteId = source.Id,
            SourceWarehouseId = source.WarehouseId,
            DestinationSiteId = destination.Id,
            DestinationWarehouseId = destination.WarehouseId,
            RequestedQuantity = input.Quantity,
            RequestReference = input.Reference,
            Status = TransferStatus.Requested
        };
        await inventory.Apply(new StockWrite(product.Id, source.Id, input.Quantity, input.Reference), "reserve");
        repository.AddTransfer(transfer);
        await repository.Save(cancellationToken);
        return Result.Ok<Guid>(transfer.Id);
    }

    public async Task<Result> ApproveTransfer(Guid id, CancellationToken cancellationToken = default)
    {
        var transfer = await repository.FindTransfer(id, cancellationToken);
        if (transfer is null)
        {
            return Result.Fail("Transfer unavailable.", StatusCodes.Status404NotFound);
        }

        scope.Demand(transfer.SourceWarehouseId);
        if (transfer.Status != TransferStatus.Requested)
        {
            return Result.Fail("Only requested transfers can be approved.", StatusCodes.Status409Conflict);
        }

        transfer.Status = TransferStatus.Approved;
        await repository.Save(cancellationToken);
        return Result.Ok();
    }

    public async Task<Result> CancelTransfer(Guid id, CancellationToken cancellationToken = default)
    {
        var transfer = await repository.FindTransfer(id, cancellationToken);
        if (transfer is null)
            return Result.Fail("Transfer unavailable.", StatusCodes.Status404NotFound);

        scope.Demand(transfer.SourceWarehouseId);
        if (transfer.Status is not (TransferStatus.Requested or TransferStatus.Approved))
            return Result.Fail("Only pending transfers can be cancelled.", StatusCodes.Status409Conflict);

        await inventory.Apply(new StockWrite(transfer.ProductId, transfer.SourceSiteId,
            transfer.RequestedQuantity, transfer.Id), "release");
        transfer.Status = TransferStatus.Cancelled;
        await repository.Save(cancellationToken);
        return Result.Ok();
    }

    public async Task<Result> DispatchTransfer(Guid id, CancellationToken cancellationToken = default)
    {
        var transfer = await repository.FindTransfer(id, cancellationToken);
        if (transfer is null)
        {
            return Result.Fail("Transfer unavailable.", StatusCodes.Status404NotFound);
        }

        scope.Demand(transfer.SourceWarehouseId);
        if (transfer.Status != TransferStatus.Approved)
        {
            return Result.Fail("Only approved transfers can be dispatched.", StatusCodes.Status409Conflict);
        }

        await inventory.Apply(new StockWrite(transfer.ProductId, transfer.SourceSiteId,
            transfer.RequestedQuantity, transfer.Id), "dispatch");
        transfer.DispatchedQuantity = transfer.RequestedQuantity;
        transfer.Status = TransferStatus.InTransit;
        await repository.Save(cancellationToken);
        return Result.Ok();
    }

    public async Task<Result> ReceiveTransfer(
        Guid id,
        ReceiveTransferInput input,
        CancellationToken cancellationToken = default)
    {
        var transfer = await repository.FindTransfer(id, cancellationToken);
        if (transfer is null)
        {
            return Result.Fail("Transfer unavailable.", StatusCodes.Status404NotFound);
        }

        scope.Demand(transfer.DestinationWarehouseId);
        if (transfer.Status is not (TransferStatus.InTransit or TransferStatus.Discrepancy))
        {
            return Result.Fail("Only in-transit transfers can be received.", StatusCodes.Status409Conflict);
        }

        if (input.Quantity > transfer.DispatchedQuantity - transfer.ReceivedQuantity ||
            (transfer.Status == TransferStatus.Discrepancy && input.Quantity == 0))
        {
            return Result.Fail("Received quantity exceeds dispatched quantity.", StatusCodes.Status409Conflict);
        }

        if (input.Reference == Guid.Empty)
        {
            return Result.Fail("A receipt reference is required.");
        }
        if (input.Quantity > 0)
        {
            await inventory.Apply(new StockWrite(transfer.ProductId, transfer.DestinationSiteId,
                input.Quantity, input.Reference), "transfer-in");
        }
        transfer.ReceivedQuantity += input.Quantity;
        transfer.DiscrepancyQuantity = ComputeDiscrepancy(transfer.DispatchedQuantity, transfer.ReceivedQuantity);
        transfer.Status = transfer.DiscrepancyQuantity > 0
            ? TransferStatus.Discrepancy
            : TransferStatus.Received;
        await repository.Save(cancellationToken);
        return Result.Ok();
    }

    public Task<IEnumerable<CustomerView>> ListCustomers(CancellationToken cancellationToken = default) =>
        repository.ListCustomers(cancellationToken);

    public async Task<Result> EditCustomer(Guid id, CustomerInput input, CancellationToken cancellationToken)
    {
        var customer = await repository.FindCustomer(id, cancellationToken);
        if (customer is null) return Result.Fail("Customer unavailable.", StatusCodes.Status404NotFound);

        customer.Name = input.Name.Trim();
        customer.Email = input.Email.Trim();
        customer.CreditLimit = decimal.Round(input.CreditLimit, 2);
        await repository.Save(cancellationToken);
        return Result.Ok();
    }

    public async Task<Result<Guid>> CreateCustomer(
        CustomerInput input,
        CancellationToken cancellationToken = default)
    {
        var customer = new Customer
        {
            Name = input.Name.Trim(),
            Email = input.Email.Trim(),
            CreditLimit = decimal.Round(input.CreditLimit, 2)
        };
        customer.Name = input.Name.Trim();
        customer.Email = input.Email.Trim();
        repository.AddCustomer(customer);
        await repository.Save(cancellationToken);
        return Result.Ok<Guid>(customer.Id);
    }

    public Task<IEnumerable<SalesOrderView>> ListOrders(CancellationToken cancellationToken = default) =>
        repository.ListOrders(scope.Warehouse, cancellationToken);

    public async Task<Result<Guid>> CreateOrder(
        SalesOrderInput input,
        CancellationToken cancellationToken = default)
    {
        if (input.Reference == Guid.Empty)
        {
            return Result.Fail<Guid>("A unique request reference is required.");
        }

        if (await repository.OrderReferenceExists(input.Reference, cancellationToken))
        {
            return Result.Fail<Guid>("Duplicate order reference.", StatusCodes.Status409Conflict);
        }

        var customer = await repository.FindCustomer(input.CustomerId, cancellationToken);
        if (customer is null)
        {
            return Result.Fail<Guid>("Customer unavailable.", StatusCodes.Status404NotFound);
        }

        var total = input.Quantity * input.UnitPrice;
        if (ExceedsCreditLimit(total, customer.CreditLimit))
        {
            return Result.Fail<Guid>("Order exceeds customer credit limit.", StatusCodes.Status409Conflict);
        }

        var site = await repository.FindSite(input.SiteId, cancellationToken);
        if (site is null)
        {
            return Result.Fail<Guid>("Site unavailable.", StatusCodes.Status404NotFound);
        }

        if (scope.Warehouse is { } assigned && assigned != site.WarehouseId)
        {
            return Result.Fail<Guid>("Warehouse access denied.", StatusCodes.Status403Forbidden);
        }

        var product = await repository.FindProduct(input.ProductId, cancellationToken);
        if (product is null)
        {
            return Result.Fail<Guid>("Product unavailable.", StatusCodes.Status404NotFound);
        }

        var balance = await repository.FindBalance(site.Id, product.Id, cancellationToken);
        var available = balance is null ? 0 : balance.OnHand - balance.Reserved;
        var hasStock = available >= input.Quantity;

        if (!hasStock && !input.AllowBackorder)
            return Result.Fail<Guid>("Insufficient stock. Backorders disabled.", StatusCodes.Status409Conflict);

        var order = new SalesOrder
        {
            CustomerId = customer.Id,
            SiteId = site.Id,
            WarehouseId = site.WarehouseId,
            ProductId = product.Id,
            OrderedQuantity = input.Quantity,
            ReservedQuantity = hasStock ? input.Quantity : 0,
            UnitPrice = decimal.Round(input.UnitPrice, 2),
            Status = hasStock ? SalesOrderStatus.Reserved : SalesOrderStatus.BackOrdered,
            RequestReference = input.Reference
        };
        if (hasStock)
        {
            await inventory.Apply(new StockWrite(product.Id, site.Id, input.Quantity, input.Reference), "reserve");
        }
        repository.AddOrder(order);
        await repository.Save(cancellationToken);
        return Result.Ok<Guid>(order.Id);
    }

    public async Task<Result> ChangeOrder(Guid id, OrderAction action, OrderMovement? input, CancellationToken cancellationToken = default)
    {
        var order = await repository.FindOrder(id, cancellationToken);
        if (order is null)
        {
            return Result.Fail("Sales order unavailable.", StatusCodes.Status404NotFound);
        }

        scope.Demand(order.WarehouseId);
        if (input is { Quantity: <= 0 } || input?.Reference == Guid.Empty)
            return Result.Fail("Positive quantity and a unique reference are required.");

        var quantity = input?.Quantity ?? order.ReservedQuantity;
        string movement;
        switch (action)
        {
            case OrderAction.Pick when order.Status == SalesOrderStatus.Reserved:
                order.Status = SalesOrderStatus.Picked;
                await repository.Save(cancellationToken);
                return Result.Ok();
            case OrderAction.Pack when order.Status == SalesOrderStatus.Picked:
                order.Status = SalesOrderStatus.Packed;
                await repository.Save(cancellationToken);
                return Result.Ok();
            case OrderAction.Allocate when order.Status == SalesOrderStatus.BackOrdered:
                quantity = order.OrderedQuantity;
                order.ReservedQuantity = quantity;
                order.Status = SalesOrderStatus.Reserved;
                movement = "reserve";
                break;
            case OrderAction.Cancel when order.Status is SalesOrderStatus.Reserved or SalesOrderStatus.BackOrdered or SalesOrderStatus.Picked or SalesOrderStatus.Packed:
                order.Status = SalesOrderStatus.Cancelled;
                order.ReservedQuantity = 0;
                movement = "release";
                break;
            case OrderAction.Dispatch or OrderAction.Ship when order.Status is (SalesOrderStatus.Reserved or SalesOrderStatus.Packed)
                && quantity <= order.ReservedQuantity:
                order.ShippedQuantity += quantity;
                order.ReservedQuantity -= quantity;
                if (order.ReservedQuantity == 0) order.Status = SalesOrderStatus.Shipped;
                movement = "ship";
                break;
            case OrderAction.Return or OrderAction.WriteOff when input != null && quantity <= order.ShippedQuantity - order.ReturnedQuantity:
                order.ReturnedQuantity += quantity;
                movement = action == OrderAction.Return ? "customer-return" : "customer-writeoff";
                break;
            default:
                return Result.Fail("Order state or quantity does not permit this action.", StatusCodes.Status409Conflict);
        }

        if (quantity > 0)
            await inventory.Apply(new StockWrite(order.ProductId, order.SiteId, quantity, input?.Reference ?? Guid.NewGuid()), movement);
        await repository.Save(cancellationToken);
        return Result.Ok();
    }

    public Task<IEnumerable<CycleCountView>> ListCounts(CancellationToken cancellationToken = default) =>
        repository.ListCounts(scope.Warehouse, cancellationToken);

    public async Task<Result<Guid>> CreateCount(
        CycleCountInput input,
        CancellationToken cancellationToken = default)
    {
        if (input.Reference == Guid.Empty)
        {
            return Result.Fail<Guid>("A unique request reference is required.");
        }

        if (await repository.CountReferenceExists(input.Reference, cancellationToken))
        {
            return Result.Fail<Guid>("Duplicate cycle count reference.", StatusCodes.Status409Conflict);
        }

        var site = await repository.FindSite(input.SiteId, cancellationToken);
        if (site is null)
        {
            return Result.Fail<Guid>("Site unavailable.", StatusCodes.Status404NotFound);
        }

        if (scope.Warehouse is { } assigned && assigned != site.WarehouseId)
        {
            return Result.Fail<Guid>("Warehouse access denied.", StatusCodes.Status403Forbidden);
        }

        if (await repository.FindProduct(input.ProductId, cancellationToken) is null)
        {
            return Result.Fail<Guid>("Product unavailable.", StatusCodes.Status404NotFound);
        }
        var balance = await repository.FindBalance(site.Id, input.ProductId, cancellationToken);
        var snapshot = balance?.OnHand ?? 0;
        var variance = ComputeVariance(snapshot, input.CountedQuantity);

        var count = new CycleCount
        {
            SiteId = site.Id,
            WarehouseId = site.WarehouseId,
            ProductId = input.ProductId,
            BalanceVersion = balance?.Version ?? [],
            SnapshotQuantity = snapshot,
            CountedQuantity = input.CountedQuantity,
            VarianceQuantity = variance,
            Reason = input.Reason.Trim(),
            Status = variance == 0 ? CountStatus.Approved : CountStatus.PendingApproval,
            RequestReference = input.Reference
        };
        repository.AddCount(count);
        await repository.Save(cancellationToken);
        return Result.Ok<Guid>(count.Id);
    }

    public async Task<Result> ApproveCount(Guid id, CancellationToken cancellationToken = default)
    {
        var count = await repository.FindCount(id, cancellationToken);
        if (count is null)
        {
            return Result.Fail("Cycle count unavailable.", StatusCodes.Status404NotFound);
        }

        scope.Demand(count.WarehouseId);
        if (count.Status != CountStatus.PendingApproval)
        {
            return Result.Fail("Only pending counts can be approved.", StatusCodes.Status409Conflict);
        }

        var current = await repository.FindBalance(count.SiteId, count.ProductId, cancellationToken);
        if (count.BalanceVersion is null || !count.BalanceVersion.SequenceEqual(current?.Version ?? []) ||
            (current?.OnHand ?? 0) != count.SnapshotQuantity)
        {
            return Result.Fail("Stock changed. Submit a fresh count.", StatusCodes.Status409Conflict);
        }
        await inventory.Apply(new StockWrite(count.ProductId, count.SiteId, Math.Abs(count.VarianceQuantity),
            count.RequestReference), count.VarianceQuantity > 0 ? "count-gain" : "count-loss");
        count.Status = CountStatus.Approved;
        await repository.Save(cancellationToken);
        return Result.Ok();
    }
}
