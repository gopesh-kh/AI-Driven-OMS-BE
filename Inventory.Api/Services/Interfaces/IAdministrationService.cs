using Inventory.Api.Dtos;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Authorized administration workflows for sites, users and role assignments.</summary>
public interface IAdministrationService
{
    /// <summary>List authorized warehouse hierarchy.</summary>
    Task<object> Sites(Guid? warehouseId);

    /// <summary>Create a warehouse, zone or location.</summary>
    Task<Guid> Create(SiteInput input);

    /// <summary>Archive a leaf site without removing history.</summary>
    Task Archive(Guid id);

    /// <summary>List registered accounts with their roles and warehouse assignments.</summary>
    Task<object> Users();

    /// <summary>Change user role, warehouse assignment or disabled status.</summary>
    Task Assign(string id, Assignment input);
}
