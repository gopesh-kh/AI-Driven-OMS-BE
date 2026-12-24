using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Services;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Authentication, self-registration, password recovery and rotating browser sessions.</summary>
[ApiController]
[AllowAnonymous]
[Route(ApiConstants.AuthRoute)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(IAccountService accounts) : ControllerBase
{
    /// <summary>Register a new account with the default read-only role.</summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        SignUpRequest input,
        CancellationToken cancellationToken)
    {
        var result = await accounts.Register(input, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Start a session and set an HTTP-only refresh cookie.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<SessionInfo>> Login(
        Credentials input,
        CancellationToken cancellationToken) =>
        await accounts.Login(input, cancellationToken) is { } session
            ? Ok(session)
            : Unauthorized();

    /// <summary>Request a password reset token for an existing account email.</summary>
    [HttpPost("forgot-password")]
    public async Task<ActionResult<ForgotPasswordResponse>> ForgotPassword(
        ForgotPasswordRequest input,
        CancellationToken cancellationToken) =>
        Ok(await accounts.ForgotPassword(input, cancellationToken));

    /// <summary>Reset an account password using a previously issued reset token.</summary>
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordRequest input,
        CancellationToken cancellationToken)
    {
        var result = await accounts.ResetPassword(input, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Rotate a valid session cookie and invalidate its predecessor.</summary>
    [HttpPost("refresh")]
    public async Task<ActionResult<SessionInfo>> Refresh(CancellationToken cancellationToken) =>
        await accounts.Refresh(Request.Cookies[AccountService.CookieName], cancellationToken) is { } session
            ? Ok(session)
            : Unauthorized();

    /// <summary>Revoke the current session and clear its cookie.</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await accounts.Logout(Request.Cookies[AccountService.CookieName], cancellationToken);
        return NoContent();
    }
}
