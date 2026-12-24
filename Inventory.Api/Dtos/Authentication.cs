using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Dtos;

/// <summary>Username and password for an existing account.</summary>
public sealed record Credentials(
    [Required, MinLength(3), MaxLength(64)] string Username,
    [Required, MinLength(1), MaxLength(256)] string Password);

/// <summary>Self-registration request for a new account (assigned the default read-only role until an administrator updates it).</summary>
public sealed record SignUpRequest(
    [Required, MinLength(3), MaxLength(64)]
    [RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "Username may contain only letters, numbers, dots, underscores and hyphens.")]
    string Username,
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MinLength(12), MaxLength(256)] string Password);

/// <summary>Request a password reset token for the given account email.</summary>
public sealed record ForgotPasswordRequest(
    [Required, EmailAddress, MaxLength(256)] string Email);

/// <summary>Reset an account password using a previously issued reset token.</summary>
public sealed record ResetPasswordRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MaxLength(2048)] string Token,
    [Required, MinLength(12), MaxLength(256)] string NewPassword);

/// <summary>Response for a forgot-password request. ResetToken is populated only in the Local environment where email delivery is deferred.</summary>
public sealed record ForgotPasswordResponse(string Message, string? ResetToken = null);

/// <summary>Short-lived bearer token and authorized navigation context.</summary>
public sealed record SessionInfo(string AccessToken, string Role, Guid? WarehouseId);
