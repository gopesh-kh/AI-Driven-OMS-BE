using System.Security.Cryptography;
using System.Text;
using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Inventory.Api.Services;

internal sealed class AccountService(
    IAccountRepository accounts,
    IHttpContextAccessor accessor,
    IHostEnvironment environment,
    SymmetricSecurityKey key,
    TimeProvider clock) : IAccountService
{
    internal const string CookieName = "oms-refresh";
    private const string ForgotPasswordMessage =
        "If an active account matches that email, a password reset instruction has been generated.";

    private static string Secret() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    private static string Digest(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private void Record(Account account, string action, string? actor = null) =>
        accounts.Record(new IdentityEvent
        {
            Actor = actor ?? account.Id,
            Subject = account.Id,
            Action = action,
            At = clock.GetUtcNow()
        });

    public async Task Register(
        SignUpRequest input,
        CancellationToken cancellationToken = default)
    {
        var username = input.Username.Trim();
        var email = input.Email.Trim();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email))
        {
            throw new WorkflowError("Username and email are required.", StatusCodes.Status400BadRequest);
        }

        if (await accounts.ByName(username, cancellationToken) is not null)
        {
            throw new WorkflowError("Username is already taken.", StatusCodes.Status409Conflict);
        }

        if (await accounts.ByEmail(email, cancellationToken) is not null)
        {
            throw new WorkflowError("Email is already registered.", StatusCodes.Status409Conflict);
        }

        var account = new Account
        {
            UserName = username,
            Email = email,
            Access = AccessRole.Auditor,
            WarehouseId = null,
            Disabled = false
        };
        Record(account, "Register");
        var failure = await accounts.CreateWithPassword(account, input.Password);
        if (failure is not null)
        {
            throw new WorkflowError(failure, StatusCodes.Status400BadRequest);
        }
    }

    public async Task<ForgotPasswordResponse> ForgotPassword(
        ForgotPasswordRequest input,
        CancellationToken cancellationToken = default)
    {
        var account = await accounts.ByEmail(input.Email.Trim(), cancellationToken);
        if (account is null || account.Disabled)
        {
            return new ForgotPasswordResponse(ForgotPasswordMessage);
        }

        var token = await accounts.GeneratePasswordResetToken(account);
        Record(account, "ForgotPassword");
        var localToken = environment.IsEnvironment("Local") ? token : null;
        return new ForgotPasswordResponse(ForgotPasswordMessage, localToken);
    }

    public async Task ResetPassword(
        ResetPasswordRequest input,
        CancellationToken cancellationToken = default)
    {
        var account = await accounts.ByEmail(input.Email.Trim(), cancellationToken);
        if (account is null || account.Disabled)
        {
            throw new WorkflowError("Invalid reset token or email.", StatusCodes.Status400BadRequest);
        }

        var failure = await accounts.ResetPassword(account, input.Token, input.NewPassword);
        if (failure is not null)
        {
            throw new WorkflowError(failure, StatusCodes.Status400BadRequest);
        }

        account.RefreshDigest = null;
        account.SessionId = Guid.NewGuid();
        Record(account, "ResetPassword");
        if (!await accounts.Update(account))
        {
            throw new WorkflowError("Account changed. Try again.", StatusCodes.Status409Conflict);
        }
    }

    public async Task<SessionInfo?> Login(
        Credentials input,
        CancellationToken cancellationToken = default)
    {
        var account = await accounts.ByName(input.Username.Trim(), cancellationToken);
        if (account is null || account.Disabled || account.PasswordHash is null)
        {
            return null;
        }

        if (!await accounts.Verify(account, input.Password))
        {
            return null;
        }

        return await Issue(account, "Login");
    }

    public async Task<SessionInfo?> Refresh(
        string? token,
        CancellationToken cancellationToken = default)
    {
        var account = await Resolve(token, cancellationToken);
        if (account is null || account.RefreshExpiry <= clock.GetUtcNow())
        {
            return null;
        }

        return await Issue(account, "Refresh");
    }

    private CookieOptions BuildRefreshCookieOptions(HttpContext context, DateTimeOffset? expires = null) =>
        new()
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Secure = !environment.IsEnvironment("Local") || context.Request.IsHttps,
            IsEssential = true,
            Path = AuthConstants.AuthCookiePath,
            Expires = expires
        };

    public async Task Logout(string? token, CancellationToken cancellationToken = default)
    {
        var account = await Resolve(token, cancellationToken);
        if (account is not null)
        {
            account.RefreshDigest = null;
            account.SessionId = Guid.NewGuid();
            Record(account, "Logout");
            await accounts.Update(account);
        }

        var context = accessor.HttpContext!;
        context.Response.Cookies.Delete(CookieName, BuildRefreshCookieOptions(context));
    }

    private async Task<Account?> Resolve(string? token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(token))
        {
            return null;
        }

        var digest = Digest(token);
        return await accounts.BySession(digest, cancellationToken);
    }

    private async Task<SessionInfo?> Issue(Account account, string action)
    {
        var now = clock.GetUtcNow();
        var secret = Secret();
        account.RefreshDigest = Digest(secret);
        account.RefreshExpiry = now.AddDays(7);
        account.SessionId = Guid.NewGuid();
        Record(account, action);
        if (!await accounts.Update(account))
        {
            return null;
        }

        var claims = new Dictionary<string, object>
        {
            ["sub"] = account.Id,
            ["role"] = account.Access.ToString(),
            ["sid"] = account.SessionId.ToString()
        };
        if (account.WarehouseId.HasValue)
        {
            claims.Add("warehouse", account.WarehouseId.Value.ToString());
        }

        var jwt = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = IdentityRegistration.Issuer,
            Audience = IdentityRegistration.Audience,
            Claims = claims,
            Expires = now.AddMinutes(15).UtcDateTime,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        });
        var context = accessor.HttpContext!;
        context.Response.Cookies.Append(
            CookieName,
            secret,
            BuildRefreshCookieOptions(context, account.RefreshExpiry));
        return new SessionInfo(jwt, account.Access.ToString(), account.WarehouseId);
    }
}
