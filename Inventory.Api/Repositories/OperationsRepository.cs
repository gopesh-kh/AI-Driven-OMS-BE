using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed class OperationsRepository(
    InventoryContext context,
    ContactProtection protection,
    IHttpContextAccessor accessor) : IOperationsRepository
{
    public async Task<IEnumerable<TransferView>> ListTransfers(
        Guid? warehouseFilter,
        CancellationToken cancellationToken = default) =>
        await context.TransferOrders
            .AsNoTracking()
            .Where(row =>
                warehouseFilter == null ||
                row.SourceWarehouseId == warehouseFilter ||
                row.DestinationWarehouseId == warehouseFilter)
            .OrderByDescending(row => row.CreatedAt)
            .Select(row => new TransferView(
                row.Id,
                row.ProductId,
                row.SourceSiteId,
                row.DestinationSiteId,
                row.RequestedQuantity,
                row.DispatchedQuantity,
                row.ReceivedQuantity,
                row.DiscrepancyQuantity,
                row.CreatedAt,
                row.UpdatedAt,
                row.Status.ToString(),
                row.RequestReference))
            .ToPagedListAsync(accessor, cancellationToken);

    public Task<TransferOrder?> FindTransfer(Guid id, CancellationToken cancellationToken = default) =>
        context.TransferOrders.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);

    public Task<bool> TransferReferenceExists(
        Guid reference,
        CancellationToken cancellationToken = default) =>
        context.TransferOrders.AsNoTracking().AnyAsync(
            row => row.RequestReference == reference,
            cancellationToken);

    public void AddTransfer(TransferOrder transfer) => context.Add(transfer);

    public async Task<IEnumerable<CustomerView>> ListCustomers(CancellationToken cancellationToken = default)
    {
        var page = await context.Customers
            .AsNoTracking()
            .OrderBy(row => row.Id)
            .Select(row => new { row.Id, row.ProtectedContact, row.CreditLimit, row.Active })
            .ToPagedListAsync(accessor, cancellationToken);
        var user = accessor.HttpContext!.User;
        var allowed = user.IsInRole(nameof(AccessRole.Administrator)) || user.IsInRole(nameof(AccessRole.SalesExecutive));
        return page.Select(row =>
        {
            var contact = allowed ? protection.Read(row.Id, row.ProtectedContact) : null;
            return new CustomerView(
                row.Id,
                contact?.Name,
                contact?.Email,
                row.CreditLimit,
                row.Active);
        }).ToArray();
    }

    public Task<Customer?> FindCustomer(Guid id, CancellationToken cancellationToken = default) =>
        context.Customers.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);

    public void AddCustomer(Customer customer) => context.Add(customer);

    public async Task<IEnumerable<SalesOrderView>> ListOrders(
        Guid? warehouseFilter,
        CancellationToken cancellationToken = default) =>
        await context.SalesOrders
            .AsNoTracking()
            .Where(row => warehouseFilter == null || row.WarehouseId == warehouseFilter)
            .OrderByDescending(row => row.CreatedAt)
            .Select(row => new SalesOrderView(
                row.Id,
                row.CustomerId,
                row.SiteId,
                row.ProductId,
                row.OrderedQuantity,
                row.ReservedQuantity,
                row.ShippedQuantity,
                row.ReturnedQuantity,
                row.UnitPrice,
                row.OrderedQuantity * row.UnitPrice,
                row.Status.ToString(),
                row.RequestReference))
            .ToPagedListAsync(accessor, cancellationToken);

    public Task<SalesOrder?> FindOrder(Guid id, CancellationToken cancellationToken = default) =>
        context.SalesOrders.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);

    public Task<bool> OrderReferenceExists(
        Guid reference,
        CancellationToken cancellationToken = default) =>
        context.SalesOrders.AsNoTracking().AnyAsync(
            row => row.RequestReference == reference,
            cancellationToken);

    public void AddOrder(SalesOrder order) => context.Add(order);

    public async Task<IEnumerable<CycleCountView>> ListCounts(
        Guid? warehouseFilter,
        CancellationToken cancellationToken = default) =>
        await context.CycleCounts
            .AsNoTracking()
            .Where(row => warehouseFilter == null || row.WarehouseId == warehouseFilter)
            .OrderByDescending(row => row.CreatedAt)
            .Select(row => new CycleCountView(
                row.Id,
                row.SiteId,
                row.ProductId,
                row.SnapshotQuantity,
                row.CountedQuantity,
                row.VarianceQuantity,
                row.Reason,
                row.Status.ToString(),
                row.RequestReference))
            .ToPagedListAsync(accessor, cancellationToken);

    public Task<CycleCount?> FindCount(Guid id, CancellationToken cancellationToken = default) =>
        context.CycleCounts.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);

    public Task<bool> CountReferenceExists(
        Guid reference,
        CancellationToken cancellationToken = default) =>
        context.CycleCounts.AsNoTracking().AnyAsync(
            row => row.RequestReference == reference,
            cancellationToken);

    public void AddCount(CycleCount count) => context.Add(count);

    public Task<Site?> FindSite(Guid id, CancellationToken cancellationToken = default) =>
        context.Sites.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, cancellationToken);

    public Task<Product?> FindProduct(Guid id, CancellationToken cancellationToken = default) =>
        context.Products.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, cancellationToken);

    public Task<Balance?> FindBalance(
        Guid siteId,
        Guid productId,
        CancellationToken cancellationToken = default) =>
        context.Balances.SingleOrDefaultAsync(
            row => row.SiteId == siteId && row.ProductId == productId,
            cancellationToken);

    public Task Save(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(
            cancellationToken == default
                ? accessor.HttpContext!.RequestAborted
                : cancellationToken);
}
