using Inventory.Api.Dtos;
using Inventory.Api.Helpers;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Transfer, sales order, customer and cycle count workflows.</summary>
public interface IOperationsService
{
    /// <summary>List authorized warehouse transfers.</summary>
    Task<IEnumerable<TransferView>> ListTransfers(CancellationToken cancellationToken = default);

    /// <summary>Request a transfer between two different locations.</summary>
    Task<Result<Guid>> CreateTransfer(TransferInput input, CancellationToken cancellationToken = default);

    /// <summary>Approve a requested transfer.</summary>
    Task<Result> ApproveTransfer(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Cancel before dispatch and release the source reservation.</summary>
    Task<Result> CancelTransfer(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Dispatch an approved transfer into transit.</summary>
    Task<Result> DispatchTransfer(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Receive a dispatched transfer at destination, tracking any discrepancy.</summary>
    Task<Result> ReceiveTransfer(
        Guid id,
        ReceiveTransferInput input,
        CancellationToken cancellationToken = default);

    /// <summary>List customers.</summary>
    Task<IEnumerable<CustomerView>> ListCustomers(CancellationToken cancellationToken = default);

    /// <summary>Create a customer record.</summary>
    Task<Result> EditCustomer(Guid id, CustomerInput input, CancellationToken cancellationToken);

    /// <summary>Create a customer with protected contact data.</summary>
    Task<Result<Guid>> CreateCustomer(CustomerInput input, CancellationToken cancellationToken = default);

    /// <summary>List authorized sales orders.</summary>
    Task<IEnumerable<SalesOrderView>> ListOrders(CancellationToken cancellationToken = default);

    /// <summary>Create a sales order, enforcing credit limit and marking shortage as back-ordered.</summary>
    Task<Result<Guid>> CreateOrder(SalesOrderInput input, CancellationToken cancellationToken = default);

    /// <summary>Apply a warehouse-scoped fulfillment transition and its stock effect atomically.</summary>
    Task<Result> ChangeOrder(Guid id, OrderAction action, OrderMovement? input, CancellationToken cancellationToken = default);

    /// <summary>List authorized cycle counts.</summary>
    Task<IEnumerable<CycleCountView>> ListCounts(CancellationToken cancellationToken = default);

    /// <summary>Record a physical cycle count and compute variance.</summary>
    Task<Result<Guid>> CreateCount(CycleCountInput input, CancellationToken cancellationToken = default);

    /// <summary>Approve a pending cycle count variance.</summary>
    Task<Result> ApproveCount(Guid id, CancellationToken cancellationToken = default);
}
