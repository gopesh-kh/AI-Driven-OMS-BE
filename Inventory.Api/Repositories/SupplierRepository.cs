using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed class SupplierRepository(
    InventoryContext context,
    IHttpContextAccessor accessor) : ISupplierRepository
{
    public async Task<IEnumerable<SupplierView>> ListSuppliers(
        string? search,
        bool includeContacts,
        CancellationToken cancellationToken = default)
    {
        return await context.Suppliers
            .AsNoTracking()
            .Where(supplier =>
                search == null ||
                supplier.Name.Contains(search) ||
                (includeContacts && supplier.ContactName.Contains(search)))
            .OrderBy(supplier => supplier.Name)
            .ThenBy(supplier => supplier.Id)
            .Select(supplier => new SupplierView(
                supplier.Id,
                supplier.Name,
                includeContacts ? supplier.ContactName : null,
                includeContacts ? supplier.ContactEmail : null,
                supplier.LeadTimeDays,
                supplier.Active))
            .ToPagedListAsync(accessor, cancellationToken);
    }

    public Task<Supplier?> FindSupplier(Guid id, CancellationToken cancellationToken = default) =>
        context.Suppliers.SingleOrDefaultAsync(supplier => supplier.Id == id, cancellationToken);

    public Task<Product?> FindProduct(Guid id, CancellationToken cancellationToken = default) =>
        context.Products.AsNoTracking().SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public async Task<SupplierPriceView?> ResolveEffectivePrice(
        Guid supplierId,
        Guid productId,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default) =>
        await context.SupplierPrices
            .AsNoTracking()
            .Where(price =>
                price.SupplierId == supplierId &&
                price.ProductId == productId &&
                price.EffectiveFrom <= asOfDate &&
                (price.EffectiveTo == null || price.EffectiveTo >= asOfDate))
            .OrderByDescending(price => price.EffectiveFrom)
            .Select(price => new SupplierPriceView(
                price.Id,
                price.SupplierId,
                price.ProductId,
                price.UnitPrice,
                price.EffectiveFrom,
                price.EffectiveTo))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<(int Total, int OnTime, int Complete)> GetDeliveryCounts(
        Guid supplierId,
        CancellationToken cancellationToken = default)
    {
        var summary = await context.SupplierDeliveryMetrics
            .AsNoTracking()
            .Where(metric => metric.SupplierId == supplierId)
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Total = group.Count(),
                OnTime = group.Count(item => item.OnTime),
                Complete = group.Count(item => item.CompleteQuantity)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return summary is null ? (0, 0, 0) : (summary.Total, summary.OnTime, summary.Complete);
    }

    public void AddSupplier(Supplier supplier) => context.Add(supplier);

    public void AddPrice(SupplierPrice price) => context.Add(price);

    public Task Save(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(
            cancellationToken == default
                ? accessor.HttpContext!.RequestAborted
                : cancellationToken);
}
