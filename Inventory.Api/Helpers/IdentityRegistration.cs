using System.Security.Cryptography;
using Inventory.Api.Constants;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Inventory.Api.Helpers;

internal static class IdentityRegistration
{
    internal const string Issuer = AuthConstants.Issuer;
    internal const string Audience = AuthConstants.Audience;

    internal static void AddAccounts(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        services.AddDbContext<AccountsContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("Accounts")));
        services.AddIdentityCore<Account>(options =>
            {
                options.Password.RequiredLength = AuthConstants.MinimumPasswordLength;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<AccountsContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        // Process-local keys invalidate access tokens on restart. Shared deployments supply a signing key.
        var secret = builder.Configuration["Identity:SigningKey"];
        if (builder.Environment.IsEnvironment("Main") && string.IsNullOrEmpty(secret))
        {
            throw new InvalidOperationException("Configure a signing key before production startup.");
        }

        var keyBytes = string.IsNullOrEmpty(secret)
            ? RandomNumberGenerator.GetBytes(64)
            : Convert.FromBase64String(secret);
        var key = new SymmetricSecurityKey(keyBytes);
        services.AddSingleton(key);
        services.AddScoped<IAccountService, AccountService>();
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = Issuer,
                ValidAudience = Audience,
                IssuerSigningKey = key,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ClockSkew = TimeSpan.Zero,
                RoleClaimType = "role",
                NameClaimType = "sub"
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async validation =>
                {
                    var accounts = validation.HttpContext.RequestServices
                        .GetRequiredService<IAccountRepository>();
                    var subject = validation.Principal?.FindFirst("sub")?.Value;
                    var hasSession = Guid.TryParse(
                        validation.Principal?.FindFirst("sid")?.Value,
                        out var session);
                    if (string.IsNullOrEmpty(subject)
                        || !hasSession
                        || !await accounts.HasActiveSession(
                            subject,
                            session,
                            validation.HttpContext.RequestAborted))
                    {
                        validation.Fail("Session expired.");
                    }
                }
            };
        });
    }
}
