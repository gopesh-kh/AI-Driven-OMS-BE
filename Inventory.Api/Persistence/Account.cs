using Microsoft.AspNetCore.Identity;

namespace Inventory.Api.Persistence;

/// <summary>Access levels persisted for application accounts.</summary>
public enum AccessRole
{
    /// <summary>Manages all warehouses and account permissions.</summary>
    Admin,
    /// <summary>Manages stock for an assigned warehouse.</summary>
    WarehouseAdmin,
    /// <summary>Manages suppliers and purchase orders.</summary>
    Buyer,
    /// <summary>Manages customers and sales orders.</summary>
    Seller,
    /// <summary>Reads permitted inventory and reports.</summary>
    User
}

/// <summary>Identity account with application access and session information.</summary>
public sealed class Account : IdentityUser
{
    /// <summary>Application permissions assigned to the account.</summary>
    public AccessRole Access { get; set; }
    /// <summary>Warehouse scope for a warehouse manager.</summary>
    public Guid? WarehouseId { get; set; }
    /// <summary>Whether sign-in and refresh are blocked for the account.</summary>
    public bool Disabled { get; set; }
    /// <summary>Digest of the current refresh token.</summary>
    public string? RefreshDigest { get; set; }
    /// <summary>Expiry of the current refresh token.</summary>
    public DateTimeOffset RefreshExpiry { get; set; }
    /// <summary>Identifies the current revocable sign-in session.</summary>
    public Guid SessionId { get; set; }
    /// <summary>Stored digest of the current password recovery code.</summary>
    public string? ResetOtpHash { get; set; }
    /// <summary>Expiry of the current password recovery code.</summary>
    public DateTimeOffset? ResetOtpExpiry { get; set; }
}

internal sealed class IdentityEvent
{
    public long Id { get; set; }
    public required string Actor { get; init; }
    public required string Subject { get; init; }
    public required string Action { get; init; }
    public DateTimeOffset At { get; init; }
}
