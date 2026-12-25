using Inventory.Api.Dtos;
using Inventory.Api.Helpers;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Authorized administration workflows for sites, users and role assignments.</summary>
public interface IAdministrationService
{
    /// <summary>List authorized warehouse hierarchy.</summary>
    Task<Result<IEnumerable<SiteView>>> Sites(Guid? warehouseId);

    /// <summary>Create a warehouse, zone or location.</summary>
    Task<Result<Guid>> Create(SiteInput input);

    /// <summary>Archive a leaf site without removing history.</summary>
    Task<Result> Archive(Guid id);

    /// <summary>List registered accounts with their roles and warehouse assignments.</summary>
    Task<IEnumerable<UserView>> Users();

    /// <summary>Change user role, warehouse assignment or disabled status.</summary>
    Task<Result> Assign(string id, Assignment input);
}
