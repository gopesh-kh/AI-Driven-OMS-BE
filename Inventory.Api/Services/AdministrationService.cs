using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

internal sealed class AdministrationService(
    IAdministrationRepository repository,
    Scope scope,
    IAccountRepository accounts,
    TimeProvider clock) : IAdministrationService
{
    public async Task<object> Sites(Guid? warehouseId)
    {
        if (warehouseId.HasValue)
        {
            scope.Demand(warehouseId.Value);
        }

        var filter = scope.Warehouse ?? warehouseId;
        return await repository.ListSites(filter);
    }

    public async Task<Guid> Create(SiteInput input)
    {
        var parent = input.ParentId is { } parentId
            ? await repository.FindSite(parentId) ?? throw new WorkflowError("Record unavailable.", 404)
            : null;
        var kind = parent?.Kind switch
        {
            null => "Warehouse",
            "Warehouse" => "Zone",
            "Zone" => "Location",
            _ => throw new WorkflowError("Locations cannot have children.")
        };

        var site = new Site
        {
            Name = Lookup.Name(input.Name),
            ParentId = input.ParentId,
            Kind = kind
        };
        site.WarehouseId = parent?.WarehouseId ?? site.Id;
        repository.AddSite(site);
        await repository.Save();
        return site.Id;
    }

    public async Task Archive(Guid id)
    {
        var site = await repository.FindSite(id) ?? throw new WorkflowError("Record unavailable.", 404);
        if (await repository.HasChildSites(id))
        {
            throw new WorkflowError("Archive child records first.", 409);
        }

        if (await repository.HasStockOnHand(id))
        {
            throw new WorkflowError("Move stock before archiving.", 409);
        }

        site.Archive(scope.Actor, clock.GetUtcNow());
        await repository.Save();
    }

    public Task<object> Users() => accounts.List();

    public async Task Assign(string id, Assignment input)
    {
        if (id == scope.Actor
            || !Enum.TryParse<AccessRole>(input.Role, out var role)
            || !Enum.IsDefined(role)
            || input.Role != role.ToString())
        {
            throw new WorkflowError("Choose another account and a valid role.");
        }

        if ((role == AccessRole.WarehouseManager) != input.WarehouseId.HasValue)
        {
            throw new WorkflowError("Invalid warehouse assignment.");
        }

        if (input.WarehouseId is { } warehouseId)
        {
            var warehouse = await repository.FindSite(warehouseId)
                ?? throw new WorkflowError("Record unavailable.", 404);
            if (warehouse.ParentId != null)
            {
                throw new WorkflowError("Invalid warehouse assignment.");
            }
        }

        var account = await accounts.ById(id) ?? throw new WorkflowError("Account unavailable.", 404);
        account.Access = role;
        account.WarehouseId = input.WarehouseId;
        account.Disabled = input.Disabled;
        account.SessionId = Guid.NewGuid();
        account.RefreshDigest = null;
        account.ConcurrencyStamp = Guid.NewGuid().ToString();
        accounts.Record(new IdentityEvent
        {
            Actor = scope.Actor,
            Subject = id,
            Action = "Assign",
            At = clock.GetUtcNow()
        });

        if (!await accounts.Update(account))
        {
            throw new WorkflowError("Account changed.", 409);
        }
    }
}
