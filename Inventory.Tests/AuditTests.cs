using System.Security.Claims;
using Inventory.Api.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Tests;

public sealed class AuditTests
{
    [Fact]
    public void UpdatePreservesCreationAndUsesAuthenticatedWriter()
    {
        using var context = new TestContext();
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var interceptor = new AuditInterceptor(accessor, TimeProvider.System);
        var record = new TestRecord { Id = 1 };
        var entry = context.Add(record);
        Assert.Throws<InvalidOperationException>(() => interceptor.ApplyAudit(context));

        accessor.HttpContext.User = Principal("creator");
        interceptor.ApplyAudit(context);
        var creation = record.CreatedAt;
        Assert.Equal(TimeSpan.Zero, creation.Offset);
        Assert.Equal(creation, record.UpdatedAt);
        Assert.Equal("creator", record.CreatedBy);
        context.ChangeTracker.AcceptAllChanges();
        entry.State = EntityState.Modified;
        accessor.HttpContext.User = Principal("editor");
        interceptor.ApplyAudit(context);
        Assert.Equal("creator", record.CreatedBy);
        Assert.Equal(creation, record.CreatedAt);
        Assert.Equal("editor", record.UpdatedBy);
        Assert.False(entry.Property(item => item.CreatedBy).IsModified);
        Assert.True(entry.Property(item => item.UpdatedAt).IsModified);
    }

    private static ClaimsPrincipal Principal(string actor) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, actor)], "Test"));

    private sealed class TestRecord : AuditableEntity
    {
        public int Id { get; set; }
    }

    private sealed class TestContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
            optionsBuilder.UseSqlServer("Server=localhost;Database=NeverOpened");

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<TestRecord>();
    }
}
