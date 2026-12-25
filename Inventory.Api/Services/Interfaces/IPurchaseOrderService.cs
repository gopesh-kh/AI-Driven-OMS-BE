using Inventory.Api.Dtos;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Purchase order lifecycle, partial receipt and supplier return workflows.</summary>
public interface IPurchaseOrderService
{
    /// <summary>List authorized purchase orders.</summary>
    Task<IEnumerable<PurchaseOrderView>> List(CancellationToken cancellationToken = default);

    /// <summary>Create a draft purchase order.</summary>
    Task<Guid> Create(PurchaseOrderInput input, CancellationToken cancellationToken = default);

    /// <summary>Submit a draft purchase order for approval.</summary>
    Task Submit(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Approve a submitted purchase order. Administrator access required.</summary>
    Task Approve(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Mark an approved purchase order as sent to the supplier.</summary>
    Task MarkSent(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Post a partial or full receipt against a sent purchase order at zero excess tolerance.</summary>
    Task<Guid> Receive(
        Guid id,
        ReceivePurchaseOrderInput input,
        CancellationToken cancellationToken = default);

    /// <summary>Post a supplier return against previously received units.</summary>
    Task<Guid> ReturnUnits(
        Guid id,
        ReturnPurchaseOrderInput input,
        CancellationToken cancellationToken = default);
}
