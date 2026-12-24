using Inventory.Api.Persistence;
using Inventory.Api.Repositories;
using Inventory.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Extensions;

internal static class ServiceCollectionRepositoryExtensions
{
    internal static IServiceCollection RegisterInventoryPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Inventory");
        ArgumentException.ThrowIfNullOrWhiteSpace(connection);
        services.AddScoped<AuditInterceptor>();
        services.AddDbContext<InventoryContext>((provider, options) => options
            .UseSqlServer(connection)
            .AddInterceptors(provider.GetRequiredService<AuditInterceptor>()));
        return services;
    }

    internal static IServiceCollection RegisterRepositories(this IServiceCollection services)
    {
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IAdministrationRepository, AdministrationRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IRuleRepository, RuleRepository>();
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();
        services.AddScoped<IOperationsRepository, OperationsRepository>();
        services.AddScoped<IInsightsRepository, InsightsRepository>();
        services.AddScoped<IHealthRepository, HealthRepository>();
        return services;
    }
}
