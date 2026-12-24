using Inventory.Api.Persistence;

namespace Inventory.Api.Repositories.Interfaces;

internal interface IAdministrationRepository
{
    Task<object> ListSites(Guid? warehouseFilter, CancellationToken cancellationToken = default);
    Task<Site?> FindSite(Guid id, CancellationToken cancellationToken = default);
    Task<bool> HasChildSites(Guid siteId, CancellationToken cancellationToken = default);
    Task<bool> HasStockOnHand(Guid siteId, CancellationToken cancellationToken = default);
    void AddSite(Site site);
    Task Save(CancellationToken cancellationToken = default);
}
