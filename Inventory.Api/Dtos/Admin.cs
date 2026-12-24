namespace Inventory.Api.Dtos;

/// <summary>Parent omitted for warehouses, a warehouse for zones or a zone for locations.</summary>
public sealed record SiteInput(string Name, Guid? ParentId);

/// <summary>Role and warehouse access settings for an existing account.</summary>
public sealed record Assignment(string Role, Guid? WarehouseId, bool Disabled);
