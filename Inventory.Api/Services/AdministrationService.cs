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
    public async Task<Result<IEnumerable<SiteView>>> Sites(Guid? warehouseId)
    {
        if (warehouseId.HasValue
            && scope.Warehouse is { } assigned
            && assigned != warehouseId.Value)
        {
            return Result.Fail<IEnumerable<SiteView>>("Warehouse access denied.", StatusCodes.Status403Forbidden);
        }

        var filter = scope.Warehouse ?? warehouseId;
        return Result.Ok<IEnumerable<SiteView>>(await repository.ListSites(filter));
    }

    public async Task<Result<Guid>> Create(SiteInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > 100)
        {
            return Result.Fail<Guid>("Enter a name up to 100 characters.");
        }

        Site? parent = null;
        if (input.ParentId is { } parentId)
        {
            parent = await repository.FindSite(parentId);
            if (parent is null)
            {
                return Result.Fail<Guid>("Record unavailable.", StatusCodes.Status404NotFound);
            }
        }

        var kind = parent?.Kind switch
        {
            null => "Warehouse",
            "Warehouse" => "Zone",
            "Zone" => "Location",
            _ => null
        };
        if (kind is null)
        {
            return Result.Fail<Guid>("Locations cannot have children.");
        }

        var site = new Site
        {
            Name = input.Name.Trim(),
            ParentId = input.ParentId,
            Kind = kind
        };
        site.WarehouseId = parent?.WarehouseId ?? site.Id;
        repository.AddSite(site);
        await repository.Save();
        return Result.Ok<Guid>(site.Id);
    }

    public async Task<Result> Archive(Guid id)
    {
        var site = await repository.FindSite(id);
        if (site is null)
        {
            return Result.Fail("Record unavailable.", StatusCodes.Status404NotFound);
        }

        if (await repository.HasChildSites(id))
        {
            return Result.Fail("Archive child records first.", StatusCodes.Status409Conflict);
        }

        if (await repository.HasStockOnHand(id))
        {
            return Result.Fail("Move stock before archiving.", StatusCodes.Status409Conflict);
        }

        site.Archive(scope.Actor, clock.GetUtcNow());
        await repository.Save();
        return Result.Ok();
    }

    public Task<IEnumerable<UserView>> Users() => accounts.List();

    public async Task<Result> Assign(string id, Assignment input)
    {
        if (id == scope.Actor
            || !Enum.TryParse<AccessRole>(input.Role, out var role)
            || !Enum.IsDefined(role)
            || input.Role != role.ToString())
        {
            return Result.Fail("Choose another account and a valid role.");
        }

        if ((role == AccessRole.WarehouseManager) != input.WarehouseId.HasValue)
        {
            return Result.Fail("Invalid warehouse assignment.");
        }

        if (input.WarehouseId is { } warehouseId)
        {
            var warehouse = await repository.FindSite(warehouseId);
            if (warehouse is null)
            {
                return Result.Fail("Record unavailable.", StatusCodes.Status404NotFound);
            }

            if (warehouse.ParentId != null)
            {
                return Result.Fail("Invalid warehouse assignment.");
            }
        }

        var account = await accounts.ById(id);
        if (account is null)
        {
            return Result.Fail("Account unavailable.", StatusCodes.Status404NotFound);
        }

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

        return await accounts.Update(account)
            ? Result.Ok()
            : Result.Fail("Account changed.", StatusCodes.Status409Conflict);
    }
}
