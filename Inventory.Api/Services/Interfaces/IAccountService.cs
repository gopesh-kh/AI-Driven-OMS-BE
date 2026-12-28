using Inventory.Api.Dtos;
using Inventory.Api.Helpers;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Authentication, self-registration, password recovery and session rotation operations.</summary>
public interface IAccountService
{
    /// <summary>Register a new account with the default read-only role.</summary>
    Task<Result> Register(SignUpRequest input, CancellationToken cancellationToken = default);

    /// <summary>Generate a password reset instruction for an active account email.</summary>
    Task<ForgotPasswordResponse> AdminReset(
        ForgotPasswordRequest input, CancellationToken cancellationToken = default);

    /// <summary>Request recovery without exposing production account information.</summary>
    Task<ForgotPasswordResponse> ForgotPassword(
        ForgotPasswordRequest input,
        CancellationToken cancellationToken = default);

    /// <summary>Reset an account password using a valid reset token.</summary>
    Task<Result> ResetPassword(
        ResetPasswordRequest input,
        CancellationToken cancellationToken = default);

    /// <summary>Validate credentials and issue a short-lived access token and refresh cookie.</summary>
    Task<SessionInfo?> Login(Credentials input, CancellationToken cancellationToken = default);

    /// <summary>Rotate an existing refresh cookie and issue a new access token.</summary>
    Task<SessionInfo?> Refresh(string? token, CancellationToken cancellationToken = default);

    /// <summary>Revoke the active session and clear the refresh cookie.</summary>
    Task Logout(string? token, CancellationToken cancellationToken = default);
}
