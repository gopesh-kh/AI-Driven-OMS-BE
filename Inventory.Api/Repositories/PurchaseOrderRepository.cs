using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed class PurchaseOrderRepository(
    InventoryContext context,
    IHttpContextAccessor accessor) : IPurchaseOrderRepository
{
    public async Task<object> ListOrders(
        Guid? warehouseFilter,
        CancellationToken cancellationToken = default) =>
        await context.Set<PurchaseOrder>()
            .AsNoTracking()
            .Where(order => warehouseFilter == null || order.WarehouseId == warehouseFilter)
            .OrderByDescending(order => order.CreatedAt)
            .ThenBy(order => order.Id)
            .Take(200)
            .Select(order => new
            {
                order.Id,
                order.SupplierId,
                order.WarehouseId,
                order.SiteId,
                order.ProductId,
                order.OrderedQuantity,
                order.ReceivedQuantity,
                order.ReturnedQuantity,
                NetReceived = order.ReceivedQuantity - order.ReturnedQuantity,
                order.UnitPrice,
                TotalAmount = order.OrderedQuantity * order.UnitPrice,
                Status = order.Status.ToString(),
                order.RequestReference,
                order.ApprovedBy,
                order.ApprovedAt,
                order.SentAt
            })
            .ToListAsync(cancellationToken);

    public Task<PurchaseOrder?> FindOrder(Guid id, CancellationToken cancellationToken = default) =>
        context.Set<PurchaseOrder>().SingleOrDefaultAsync(order => order.Id == id, cancellationToken);

    public Task<PurchaseOrder?> FindByReference(
        Guid reference,
        CancellationToken cancellationToken = default) =>
        context.Set<PurchaseOrder>()
            .AsNoTracking()
            .SingleOrDefaultAsync(order => order.RequestReference == reference, cancellationToken);

    public Task<Supplier?> FindSupplier(Guid id, CancellationToken cancellationToken = default) =>
        context.Set<Supplier>().AsNoTracking().SingleOrDefaultAsync(supplier => supplier.Id == id, cancellationToken);

    public Task<Site?> FindSite(Guid id, CancellationToken cancellationToken = default) =>
        context.Set<Site>().AsNoTracking().SingleOrDefaultAsync(site => site.Id == id, cancellationToken);

    public Task<Product?> FindProduct(Guid id, CancellationToken cancellationToken = default) =>
        context.Set<Product>().AsNoTracking().SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public void AddOrder(PurchaseOrder order) => context.Add(order);

    public Task Save(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(
            cancellationToken == default
                ? accessor.HttpContext!.RequestAborted
                : cancellationToken);
}
