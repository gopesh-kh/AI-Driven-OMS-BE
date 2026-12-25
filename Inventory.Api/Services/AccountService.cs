using System.Globalization;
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
    TimeProvider clock,
    IEmailService? emailService = null) : IAccountService
{
    internal const string CookieName = "oms-refresh";
    private const string ForgotPasswordMessage =
        "If an account matches that email, a 4-digit reset OTP has been sent.";
    private static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(10);

    private static string Secret() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    private static string GenerateFourDigitOtp() =>
        RandomNumberGenerator.GetInt32(1000, 10000).ToString(CultureInfo.InvariantCulture);

    private static string Digest(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static string OtpDigest(string accountId, string otp) =>
        Digest($"{accountId}:{otp.Trim()}");

    private void Record(Account account, string action, string? actor = null) =>
        accounts.Record(new IdentityEvent
        {
            Actor = actor ?? account.Id,
            Subject = account.Id,
            Action = action,
            At = clock.GetUtcNow()
        });

    public async Task<Result> Register(
        SignUpRequest input,
        CancellationToken cancellationToken = default)
    {
        var username = input.Username.Trim();
        var email = input.Email.Trim();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email))
        {
            return Result.Fail("Username and email are required.", StatusCodes.Status400BadRequest);
        }

        if (await accounts.ByName(username, cancellationToken) is not null)
        {
            return Result.Fail("Username is already taken.", StatusCodes.Status409Conflict);
        }

        if (await accounts.ByEmail(email, cancellationToken) is not null)
        {
            return Result.Fail("Email is already registered.", StatusCodes.Status409Conflict);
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
        return failure is not null
            ? Result.Fail(failure, StatusCodes.Status400BadRequest)
            : Result.Ok();
    }

    public Task<ForgotPasswordResponse> ForgotPassword(
        ForgotPasswordRequest input, CancellationToken cancellationToken = default) =>
        environment.IsEnvironment("Local")
            ? IssueRecovery(input, null, cancellationToken)
            : Task.FromResult(new ForgotPasswordResponse(ForgotPasswordMessage));

    public Task<ForgotPasswordResponse> AdminReset(
        ForgotPasswordRequest input, CancellationToken cancellationToken = default)
    {
        var user = accessor.HttpContext?.User;
        if (user?.IsInRole(nameof(AccessRole.Administrator)) != true || user.FindFirst("sub")?.Value is not { } actor)
            throw new WorkflowError("Administrator access required.", StatusCodes.Status403Forbidden);
        return IssueRecovery(input, actor, cancellationToken);
    }

    private async Task<ForgotPasswordResponse> IssueRecovery(
        ForgotPasswordRequest input, string? actor,
        CancellationToken cancellationToken = default)
    {
        var account = await accounts.ByEmail(input.Email.Trim(), cancellationToken);
        if (account is null || account.Disabled)
        {
            return new ForgotPasswordResponse(ForgotPasswordMessage);
        }

        var otp = GenerateFourDigitOtp();
        account.ResetOtpHash = OtpDigest(account.Id, otp);
        account.ResetOtpExpiry = clock.GetUtcNow().Add(OtpLifetime);
        Record(account, actor is null ? "ForgotPassword" : "AdminReset", actor);
        if (!await accounts.Update(account))
            throw new WorkflowError("Account changed.", StatusCodes.Status409Conflict);
        if (emailService is not null && !string.IsNullOrWhiteSpace(account.Email))
        {
            await emailService.QueueAsync(
                new EmailMessage(
                    account.Email,
                    "Your Inventory OMS password reset OTP",
                    EmailTemplates.PasswordReset(otp),
                    "PasswordReset"),
                cancellationToken);
        }
        return new ForgotPasswordResponse(ForgotPasswordMessage, otp);
    }

    public async Task<Result> ResetPassword(
        ResetPasswordRequest input,
        CancellationToken cancellationToken = default)
    {
        var account = await accounts.ByEmail(input.Email.Trim(), cancellationToken);
        var submittedOtp = input.Token.Trim();
        if (account is null || account.Disabled || string.IsNullOrEmpty(account.ResetOtpHash))
        {
            return Result.Fail("Invalid or expired 4-digit OTP.", StatusCodes.Status400BadRequest);
        }

        if (account.ResetOtpExpiry is null || account.ResetOtpExpiry <= clock.GetUtcNow())
        {
            return Result.Fail("Invalid or expired 4-digit OTP.", StatusCodes.Status400BadRequest);
        }

        var expectedBytes = Encoding.UTF8.GetBytes(account.ResetOtpHash);
        var actualBytes = Encoding.UTF8.GetBytes(OtpDigest(account.Id, submittedOtp));
        if (!CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
        {
            return Result.Fail("Invalid or expired 4-digit OTP.", StatusCodes.Status400BadRequest);
        }

        var internalToken = await accounts.GeneratePasswordResetToken(account);
        var failure = await accounts.ResetPassword(account, internalToken, input.NewPassword);
        if (failure is not null)
        {
            return Result.Fail(failure, StatusCodes.Status400BadRequest);
        }

        account.ResetOtpHash = null;
        account.ResetOtpExpiry = null;

        account.RefreshDigest = null;
        account.SessionId = Guid.NewGuid();
        Record(account, "ResetPassword");
        return await accounts.Update(account)
            ? Result.Ok()
            : Result.Fail("Account changed. Try again.", StatusCodes.Status409Conflict);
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
