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
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[Route(ApiConstants.AuthRoute)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(IAccountService accounts) : ControllerBase
{
    /// <summary>Register a new account with the default read-only role.</summary>
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Register(
        SignUpRequest input,
        CancellationToken cancellationToken)
    {
        var result = await accounts.Register(input, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Start a session and set an HTTP-only refresh cookie.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<SessionInfo>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SessionInfo>> Login(
        Credentials input,
        CancellationToken cancellationToken) =>
        await accounts.Login(input, cancellationToken) is { } session
            ? Ok(session)
            : Unauthorized();

    /// <summary>Request a password reset token for an existing account email.</summary>
    [AllowAnonymous]
    [HttpPost("forgot-password")]
    [ProducesResponseType<ForgotPasswordResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ForgotPasswordResponse>> ForgotPassword(
        ForgotPasswordRequest input,
        CancellationToken cancellationToken) =>
        Ok(await accounts.ForgotPassword(input, cancellationToken));

    /// <summary>Issue a single-use recovery token after an administrator verifies the account owner.</summary>
    [HttpPost("admin-reset")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType<ForgotPasswordResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ForgotPasswordResponse>> AdminReset(
        ForgotPasswordRequest input, CancellationToken cancellationToken) =>
        Ok(await accounts.AdminReset(input, cancellationToken));

    /// <summary>Reset an account password using a previously issued reset token.</summary>
    [AllowAnonymous]
    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordRequest input,
        CancellationToken cancellationToken)
    {
        var result = await accounts.ResetPassword(input, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Rotate a valid session cookie and invalidate its predecessor.</summary>
    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType<SessionInfo>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SessionInfo>> Refresh(CancellationToken cancellationToken) =>
        await accounts.Refresh(Request.Cookies[AccountService.CookieName], cancellationToken) is { } session
            ? Ok(session)
            : Unauthorized();

    /// <summary>Revoke the current session and clear its cookie.</summary>
    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await accounts.Logout(Request.Cookies[AccountService.CookieName], cancellationToken);
        return NoContent();
    }
}
