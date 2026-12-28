namespace Inventory.Api.Persistence;

/// <summary>Shared server-managed provenance for persisted inventory records.</summary>
public abstract class AuditableEntity
{
    /// <summary>UTC instant of insertion.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Stable identifier of the creator.</summary>
    public string CreatedBy { get; private set; } = string.Empty;

    /// <summary>UTC instant of the last write, initially equal to creation.</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Stable identifier of the last writer.</summary>
    public string UpdatedBy { get; private set; } = string.Empty;

    internal void Stamp(string actor, DateTimeOffset timestamp, bool inserting)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        UpdatedBy = actor;
        UpdatedAt = timestamp.ToUniversalTime();
        if (inserting)
        {
            CreatedAt = UpdatedAt;
            CreatedBy = UpdatedBy;
        }
    }
}
