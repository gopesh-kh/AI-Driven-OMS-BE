using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed class AdministrationRepository(
    InventoryContext context,
    IHttpContextAccessor accessor) : IAdministrationRepository
{
    public async Task<object> ListSites(
        Guid? warehouseFilter,
        CancellationToken cancellationToken = default)
    {
        return await context.Set<Site>()
            .AsNoTracking()
            .Where(site => warehouseFilter == null || site.WarehouseId == warehouseFilter)
            .OrderBy(site => site.Name)
            .ThenBy(site => site.Id)
            .Take(200)
            .Select(site => new
            {
                site.Id,
                site.Name,
                site.Kind,
                site.ParentId,
                site.WarehouseId
            })
            .ToListAsync(cancellationToken);
    }

    public Task<Site?> FindSite(Guid id, CancellationToken cancellationToken = default) =>
        context.Set<Site>().SingleOrDefaultAsync(site => site.Id == id, cancellationToken);

    public Task<bool> HasChildSites(Guid siteId, CancellationToken cancellationToken = default) =>
        context.Set<Site>()
            .AsNoTracking()
            .AnyAsync(child => child.ParentId == siteId, cancellationToken);

    public Task<bool> HasStockOnHand(Guid siteId, CancellationToken cancellationToken = default) =>
        context.Set<Balance>()
            .AsNoTracking()
            .AnyAsync(row => row.SiteId == siteId && row.OnHand > 0, cancellationToken);

    public void AddSite(Site site) => context.Add(site);

    public Task Save(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(
            cancellationToken == default
                ? accessor.HttpContext!.RequestAborted
                : cancellationToken);
}
