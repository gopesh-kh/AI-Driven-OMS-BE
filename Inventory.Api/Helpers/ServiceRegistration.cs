using Inventory.Api.Persistence;
using Inventory.Api.Repositories;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services;
using Inventory.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Helpers;

internal static class ServiceRegistration
{
    internal static void AddInventory(this IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Inventory");
        ArgumentException.ThrowIfNullOrWhiteSpace(connection);
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuditInterceptor>();
        services.AddDbContext<InventoryContext>((provider, options) => options
            .UseSqlServer(connection)
            .AddInterceptors(provider.GetRequiredService<AuditInterceptor>()));

        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IAdministrationRepository, AdministrationRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IHealthRepository, HealthRepository>();

        services.AddScoped<IAdministrationService, AdministrationService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IHealthService, HealthService>();
    }
}
