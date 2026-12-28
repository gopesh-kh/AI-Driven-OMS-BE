using System.ComponentModel.DataAnnotations;
namespace Inventory.Api.Persistence;

internal abstract class Record : AuditableEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [Timestamp] public byte[] Version { get; set; } = [];
    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public string? DeletedBy { get; private set; }
    public void Archive(string actor, DateTimeOffset timestamp) { IsDeleted = true; DeletedBy = actor; DeletedAt = timestamp; }
}
internal sealed class AuditHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RecordId { get; init; }
    public required string Entity { get; init; }
    public required string Actor { get; init; }
    public required string Action { get; init; }
    public required string TraceId { get; init; }
    public DateTimeOffset At { get; init; }
}
internal sealed class Site : Record
{
    [MaxLength(100)] public required string Name { get; set; }
    public Guid? ParentId { get; set; }
    public Guid WarehouseId { get; set; }
    public required string Kind { get; set; }
}
