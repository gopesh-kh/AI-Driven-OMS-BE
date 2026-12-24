using Inventory.Api.Constants;

namespace Inventory.Api.Middleware;

/// <summary>Applies baseline HTTP security headers to all API responses.</summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment environment)
{
    /// <summary>Adds defensive security headers before forwarding the request.</summary>
    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers[HeaderConstants.ContentTypeOptions] = HeaderConstants.NoSniff;
        headers[HeaderConstants.FrameOptions] = HeaderConstants.Deny;
        headers[HeaderConstants.ReferrerPolicy] = HeaderConstants.StrictOriginWhenCrossOrigin;
        headers[HeaderConstants.PermissionsPolicy] = HeaderConstants.PermissionsPolicyValue;
        headers[HeaderConstants.CrossDomainPolicies] = HeaderConstants.None;
        headers[HeaderConstants.CrossOriginOpenerPolicy] = HeaderConstants.SameOrigin;
        headers[HeaderConstants.CrossOriginResourcePolicy] = HeaderConstants.SameOrigin;

        var isSwagger = environment.IsEnvironment("Local")
            && context.Request.Path.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase);
        if (!isSwagger)
        {
            headers[HeaderConstants.ContentSecurityPolicy] = HeaderConstants.ApiCspValue;
        }

        if (!environment.IsEnvironment("Local") && context.Request.IsHttps)
        {
            headers[HeaderConstants.StrictTransportSecurity] = HeaderConstants.HstsValue;
        }

        return next(context);
    }
}
