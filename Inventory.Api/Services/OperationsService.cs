using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

internal sealed class OperationsService(
    IOperationsRepository repository,
    Scope scope) : IOperationsService
{
    internal static bool IsSameSite(Guid sourceId, Guid destinationId) => sourceId == destinationId;

    internal static int ComputeDiscrepancy(int dispatched, int received) =>
        Math.Max(0, dispatched - received);

    internal static bool ExceedsCreditLimit(decimal orderTotal, decimal creditLimit) =>
        orderTotal > creditLimit;

    internal static int ComputeVariance(int snapshot, int counted) => counted - snapshot;

    public Task<object> ListTransfers(CancellationToken cancellationToken = default) =>
        repository.ListTransfers(scope.Warehouse, cancellationToken);

    public async Task<Result<Guid>> CreateTransfer(
        TransferInput input,
        CancellationToken cancellationToken = default)
    {
        if (IsSameSite(input.SourceSiteId, input.DestinationSiteId))
        {
            return Result<Guid>.Fail("Source and destination sites must differ.");
        }

        if (input.Reference == Guid.Empty)
        {
            return Result<Guid>.Fail("A unique request reference is required.");
        }

        if (await repository.TransferReferenceExists(input.Reference, cancellationToken))
        {
            return Result<Guid>.Fail("Duplicate transfer reference.", StatusCodes.Status409Conflict);
        }

        var source = await repository.FindSite(input.SourceSiteId, cancellationToken);
        var destination = await repository.FindSite(input.DestinationSiteId, cancellationToken);
        if (source is null || destination is null)
        {
            return Result<Guid>.Fail("Site unavailable.", StatusCodes.Status404NotFound);
        }

        if (scope.Warehouse is { } assigned && assigned != source.WarehouseId)
        {
            return Result<Guid>.Fail("Warehouse access denied.", StatusCodes.Status403Forbidden);
        }

        var product = await repository.FindProduct(input.ProductId, cancellationToken);
        if (product is null)
        {
            return Result<Guid>.Fail("Product unavailable.", StatusCodes.Status404NotFound);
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
        repository.AddTransfer(transfer);
        await repository.Save(cancellationToken);
        return Result<Guid>.Ok(transfer.Id);
    }

    public async Task<Result> ApproveTransfer(Guid id, CancellationToken cancellationToken = default)
    {
        var transfer = await repository.FindTransfer(id, cancellationToken);
        if (transfer is null)
        {
            return Result.Fail("Transfer unavailable.", StatusCodes.Status404NotFound);
        }

        if (transfer.Status != TransferStatus.Requested)
        {
            return Result.Fail("Only requested transfers can be approved.", StatusCodes.Status409Conflict);
        }

        transfer.Status = TransferStatus.Approved;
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

        if (transfer.Status != TransferStatus.Approved)
        {
            return Result.Fail("Only approved transfers can be dispatched.", StatusCodes.Status409Conflict);
        }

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

        if (transfer.Status != TransferStatus.InTransit)
        {
            return Result.Fail("Only in-transit transfers can be received.", StatusCodes.Status409Conflict);
        }

        if (input.Quantity > transfer.DispatchedQuantity)
        {
            return Result.Fail("Received quantity exceeds dispatched quantity.", StatusCodes.Status409Conflict);
        }

        transfer.ReceivedQuantity = input.Quantity;
        transfer.DiscrepancyQuantity = ComputeDiscrepancy(transfer.DispatchedQuantity, input.Quantity);
        transfer.Status = transfer.DiscrepancyQuantity > 0
            ? TransferStatus.Discrepancy
            : TransferStatus.Received;
        await repository.Save(cancellationToken);
        return Result.Ok();
    }

    public Task<object> ListCustomers(CancellationToken cancellationToken = default) =>
        repository.ListCustomers(cancellationToken);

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
        repository.AddCustomer(customer);
        await repository.Save(cancellationToken);
        return Result<Guid>.Ok(customer.Id);
    }

    public Task<object> ListOrders(CancellationToken cancellationToken = default) =>
        repository.ListOrders(scope.Warehouse, cancellationToken);

    public async Task<Result<Guid>> CreateOrder(
        SalesOrderInput input,
        CancellationToken cancellationToken = default)
    {
        if (input.Reference == Guid.Empty)
        {
            return Result<Guid>.Fail("A unique request reference is required.");
        }

        if (await repository.OrderReferenceExists(input.Reference, cancellationToken))
        {
            return Result<Guid>.Fail("Duplicate order reference.", StatusCodes.Status409Conflict);
        }

        var customer = await repository.FindCustomer(input.CustomerId, cancellationToken);
        if (customer is null)
        {
            return Result<Guid>.Fail("Customer unavailable.", StatusCodes.Status404NotFound);
        }

        var total = input.Quantity * input.UnitPrice;
        if (ExceedsCreditLimit(total, customer.CreditLimit))
        {
            return Result<Guid>.Fail("Order exceeds customer credit limit.", StatusCodes.Status409Conflict);
        }

        var site = await repository.FindSite(input.SiteId, cancellationToken);
        if (site is null)
        {
            return Result<Guid>.Fail("Site unavailable.", StatusCodes.Status404NotFound);
        }

        if (scope.Warehouse is { } assigned && assigned != site.WarehouseId)
        {
            return Result<Guid>.Fail("Warehouse access denied.", StatusCodes.Status403Forbidden);
        }

        var product = await repository.FindProduct(input.ProductId, cancellationToken);
        if (product is null)
        {
            return Result<Guid>.Fail("Product unavailable.", StatusCodes.Status404NotFound);
        }

        var balance = await repository.FindBalance(site.Id, product.Id, cancellationToken);
        var available = balance is null ? 0 : balance.OnHand - balance.Reserved;
        var hasStock = available >= input.Quantity;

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
        repository.AddOrder(order);
        await repository.Save(cancellationToken);
        return Result<Guid>.Ok(order.Id);
    }

    public async Task<Result> ShipOrder(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await repository.FindOrder(id, cancellationToken);
        if (order is null)
        {
            return Result.Fail("Sales order unavailable.", StatusCodes.Status404NotFound);
        }

        if (order.Status != SalesOrderStatus.Reserved)
        {
            return Result.Fail("Only reserved orders can be shipped.", StatusCodes.Status409Conflict);
        }

        order.ShippedQuantity = order.ReservedQuantity;
        order.Status = SalesOrderStatus.Shipped;
        await repository.Save(cancellationToken);
        return Result.Ok();
    }

    public Task<object> ListCounts(CancellationToken cancellationToken = default) =>
        repository.ListCounts(scope.Warehouse, cancellationToken);

    public async Task<Result<Guid>> CreateCount(
        CycleCountInput input,
        CancellationToken cancellationToken = default)
    {
        if (input.Reference == Guid.Empty)
        {
            return Result<Guid>.Fail("A unique request reference is required.");
        }

        if (await repository.CountReferenceExists(input.Reference, cancellationToken))
        {
            return Result<Guid>.Fail("Duplicate cycle count reference.", StatusCodes.Status409Conflict);
        }

        var site = await repository.FindSite(input.SiteId, cancellationToken);
        if (site is null)
        {
            return Result<Guid>.Fail("Site unavailable.", StatusCodes.Status404NotFound);
        }

        if (scope.Warehouse is { } assigned && assigned != site.WarehouseId)
        {
            return Result<Guid>.Fail("Warehouse access denied.", StatusCodes.Status403Forbidden);
        }

        var balance = await repository.FindBalance(site.Id, input.ProductId, cancellationToken);
        var snapshot = balance?.OnHand ?? 0;
        var variance = ComputeVariance(snapshot, input.CountedQuantity);

        var count = new CycleCount
        {
            SiteId = site.Id,
            WarehouseId = site.WarehouseId,
            ProductId = input.ProductId,
            SnapshotQuantity = snapshot,
            CountedQuantity = input.CountedQuantity,
            VarianceQuantity = variance,
            Reason = input.Reason.Trim(),
            Status = variance == 0 ? CountStatus.Approved : CountStatus.PendingApproval,
            RequestReference = input.Reference
        };
        repository.AddCount(count);
        await repository.Save(cancellationToken);
        return Result<Guid>.Ok(count.Id);
    }

    public async Task<Result> ApproveCount(Guid id, CancellationToken cancellationToken = default)
    {
        var count = await repository.FindCount(id, cancellationToken);
        if (count is null)
        {
            return Result.Fail("Cycle count unavailable.", StatusCodes.Status404NotFound);
        }

        if (count.Status != CountStatus.PendingApproval)
        {
            return Result.Fail("Only pending counts can be approved.", StatusCodes.Status409Conflict);
        }

        count.Status = CountStatus.Approved;
        await repository.Save(cancellationToken);
        return Result.Ok();
    }
}
