namespace Inventory.Api.Constants;

internal static class HeaderConstants
{
    internal const string ContentTypeOptions = "X-Content-Type-Options";
    internal const string FrameOptions = "X-Frame-Options";
    internal const string ReferrerPolicy = "Referrer-Policy";
    internal const string PermissionsPolicy = "Permissions-Policy";
    internal const string CrossDomainPolicies = "X-Permitted-Cross-Domain-Policies";
    internal const string CrossOriginOpenerPolicy = "Cross-Origin-Opener-Policy";
    internal const string CrossOriginResourcePolicy = "Cross-Origin-Resource-Policy";
    internal const string ContentSecurityPolicy = "Content-Security-Policy";
    internal const string StrictTransportSecurity = "Strict-Transport-Security";

    internal const string NoSniff = "nosniff";
    internal const string Deny = "DENY";
    internal const string StrictOriginWhenCrossOrigin = "strict-origin-when-cross-origin";
    internal const string PermissionsPolicyValue = "camera=(), microphone=(), geolocation=()";
    internal const string None = "none";
    internal const string SameOrigin = "same-origin";
    internal const string ApiCspValue = "default-src 'none'; frame-ancestors 'none'";
    internal const string HstsValue = "max-age=31536000; includeSubDomains";
}
