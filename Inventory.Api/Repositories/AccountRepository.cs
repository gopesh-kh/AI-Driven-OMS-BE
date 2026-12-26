using Inventory.Api.Dtos;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed class AccountRepository(
    InventoryContext database,
    UserManager<Account> users,
    SignInManager<Account> signIn) : IAccountRepository
{
    public Task<Account?> ByName(string username, CancellationToken cancellationToken = default) =>
        users.FindByNameAsync(username);

    public Task<Account?> ByEmail(string email, CancellationToken cancellationToken = default) =>
        users.FindByEmailAsync(email);

    public Task<Account?> BySession(string digest, CancellationToken cancellationToken = default) =>
        database.Users.SingleOrDefaultAsync(
            account => account.RefreshDigest == digest && !account.Disabled,
            cancellationToken);

    public Task<Account?> ById(string id, CancellationToken cancellationToken = default) =>
        users.FindByIdAsync(id);

    public Task<bool> HasActiveSession(
        string accountId,
        Guid sessionId,
        CancellationToken cancellationToken = default) =>
        database.Users.AsNoTracking().AnyAsync(
            account => account.Id == accountId && account.SessionId == sessionId && !account.Disabled,
            cancellationToken);

    public async Task<IEnumerable<UserView>> List(CancellationToken cancellationToken = default)
    {
        var records = await database.Users
            .AsNoTracking()
            .OrderBy(user => user.UserName)
            .ThenBy(user => user.Id)
            .Take(200)
            .Select(user => new
            {
                user.Id,
                user.UserName,
                user.Email,
                user.Access,
                user.WarehouseId,
                user.Disabled
            })
            .ToListAsync(cancellationToken);

        return records.Select(user => new UserView(
                user.Id,
                user.UserName,
                user.Email,
                user.Access.ToString(),
                user.WarehouseId,
                user.Disabled));
    }

    public async Task<string?> CreateWithPassword(Account account, string password)
    {
        var result = await users.CreateAsync(account, password);
        return result.Succeeded
            ? null
            : string.Join(" ", result.Errors.Select(error => error.Description));
    }

    public async Task<bool> Verify(Account account, string password) =>
        (await signIn.CheckPasswordSignInAsync(account, password, lockoutOnFailure: true)).Succeeded;

    public async Task<bool> Update(Account account) =>
        (await users.UpdateAsync(account)).Succeeded;

    public Task<string> GeneratePasswordResetToken(Account account) =>
        users.GeneratePasswordResetTokenAsync(account);

    public async Task<string?> ResetPassword(Account account, string token, string newPassword)
    {
        var result = await users.ResetPasswordAsync(account, token, newPassword);
        return result.Succeeded
            ? null
            : string.Join(" ", result.Errors.Select(error => error.Description));
    }

    public void Record(IdentityEvent entry) => database.IdentityHistory.Add(entry);
}
