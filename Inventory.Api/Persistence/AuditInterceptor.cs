using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Inventory.Api.Persistence;

internal sealed class AuditInterceptor(IHttpContextAccessor accessor, TimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ApplyAudit(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ApplyAudit(eventData.Context);
        return ValueTask.FromResult(result);
    }

    internal void ApplyAudit(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var timestamp = clock.GetUtcNow();
        var identity = accessor.HttpContext?.User.Identities.FirstOrDefault(identity => identity.IsAuthenticated);
        var actor = identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? identity?.FindFirst("sub")?.Value;
        var invalidBusinessWrite = context.ChangeTracker.Entries().Any(entry =>
            (entry.Entity is AuditableEntity or AuditHistory or Movement) && entry.State == EntityState.Deleted
            || (entry.Entity is AuditHistory or Movement) && entry.State == EntityState.Modified);
        if (invalidBusinessWrite)
            throw new InvalidOperationException("Archive business records instead.");
        var writes = context.ChangeTracker.Entries<AuditableEntity>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified).ToList();

        foreach (var entry in writes)
        {
            // Never attribute unauthenticated writes to a privileged system account.
            if (string.IsNullOrWhiteSpace(actor))
            {
                throw new InvalidOperationException("An authenticated audit identity is required.");
            }

            var inserting = entry.State == EntityState.Added;
            entry.Entity.Stamp(actor, timestamp, inserting);
            if (context is InventoryContext inventory && entry.Entity is Record record)
                inventory.History.Add(new AuditHistory { RecordId = record.Id, Entity = record.GetType().Name, Actor = actor, At = timestamp, TraceId = accessor.HttpContext!.TraceIdentifier, Action = inserting ? "Create" : record.IsDeleted ? "Archive" : "Update" });
            if (!inserting)
            {
                entry.Property(record => record.CreatedAt).IsModified = false;
                entry.Property(record => record.CreatedBy).IsModified = false;
                entry.Property(record => record.UpdatedAt).IsModified = true;
                entry.Property(record => record.UpdatedBy).IsModified = true;
            }
        }
    }
}
