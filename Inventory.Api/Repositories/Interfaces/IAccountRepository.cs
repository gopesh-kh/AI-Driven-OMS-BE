using Inventory.Api.Dtos;
using Inventory.Api.Persistence;

namespace Inventory.Api.Repositories.Interfaces;

internal interface IAccountRepository
{
    Task<Account?> ByName(string username, CancellationToken cancellationToken = default);
    Task<Account?> ByEmail(string email, CancellationToken cancellationToken = default);
    Task<Account?> BySession(string digest, CancellationToken cancellationToken = default);
    Task<Account?> ById(string id, CancellationToken cancellationToken = default);
    Task<bool> HasActiveSession(string accountId, Guid sessionId, CancellationToken cancellationToken = default);
    Task<IEnumerable<UserView>> List(CancellationToken cancellationToken = default);
    Task<string?> CreateWithPassword(Account account, string password);
    Task<bool> Verify(Account account, string password);
    Task<bool> Update(Account account);
    Task<string> GeneratePasswordResetToken(Account account);
    Task<string?> ResetPassword(Account account, string token, string newPassword);
    void Record(IdentityEvent entry);
}
