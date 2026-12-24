using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed class SupplierRepository(
    InventoryContext context,
    IHttpContextAccessor accessor) : ISupplierRepository
{
    public async Task<object> ListSuppliers(
        string? search,
        CancellationToken cancellationToken = default) =>
        await context.Set<Supplier>()
            .AsNoTracking()
            .Where(supplier =>
                search == null ||
                supplier.Name.Contains(search) ||
                supplier.ContactName.Contains(search))
            .OrderBy(supplier => supplier.Name)
            .ThenBy(supplier => supplier.Id)
            .Take(200)
            .Select(supplier => new
            {
                supplier.Id,
                supplier.Name,
                supplier.ContactName,
                supplier.ContactEmail,
                supplier.LeadTimeDays,
                supplier.Active
            })
            .ToListAsync(cancellationToken);

    public Task<Supplier?> FindSupplier(Guid id, CancellationToken cancellationToken = default) =>
        context.Set<Supplier>().SingleOrDefaultAsync(supplier => supplier.Id == id, cancellationToken);

    public Task<Product?> FindProduct(Guid id, CancellationToken cancellationToken = default) =>
        context.Set<Product>().AsNoTracking().SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public async Task<object?> ResolveEffectivePrice(
        Guid supplierId,
        Guid productId,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default) =>
        await context.Set<SupplierPrice>()
            .AsNoTracking()
            .Where(price =>
                price.SupplierId == supplierId &&
                price.ProductId == productId &&
                price.EffectiveFrom <= asOfDate &&
                (price.EffectiveTo == null || price.EffectiveTo >= asOfDate))
            .OrderByDescending(price => price.EffectiveFrom)
            .Select(price => new
            {
                price.Id,
                price.SupplierId,
                price.ProductId,
                price.UnitPrice,
                price.EffectiveFrom,
                price.EffectiveTo
            })
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<(int Total, int OnTime, int Complete)> GetDeliveryCounts(
        Guid supplierId,
        CancellationToken cancellationToken = default)
    {
        var summary = await context.Set<SupplierDeliveryMetric>()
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
