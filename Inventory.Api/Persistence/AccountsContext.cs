using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Persistence;

internal enum AccessRole
{
    Administrator,
    WarehouseManager,
    ProcurementOfficer,
    SalesExecutive,
    Auditor
}

internal sealed class Account : IdentityUser
{
    public AccessRole Access { get; set; }
    public Guid? WarehouseId { get; set; }
    public bool Disabled { get; set; }
    public string? RefreshDigest { get; set; }
    public DateTimeOffset RefreshExpiry { get; set; }
    public Guid SessionId { get; set; }
    public string? ResetOtpHash { get; set; }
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

internal sealed class AccountsContext(DbContextOptions<AccountsContext> options)
    : IdentityDbContext<Account>(options)
{
    public DbSet<IdentityEvent> History => Set<IdentityEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Account>().HasIndex(account => account.RefreshDigest).IsUnique();
    }
}
