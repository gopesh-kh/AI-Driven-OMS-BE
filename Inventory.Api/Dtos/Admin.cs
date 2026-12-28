using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Dtos;

/// <summary>Parent omitted for warehouses, a warehouse for zones or a zone for locations.</summary>
public sealed record SiteInput(
    [Required, MinLength(1), MaxLength(100)] string Name,
    Guid? ParentId);

/// <summary>Role and warehouse access settings for an existing account.</summary>
public sealed record Assignment(
    [Required, MaxLength(32)] string Role,
    Guid? WarehouseId,
    bool Disabled);
