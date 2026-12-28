namespace Inventory.Api.Constants;

internal static class AuthConstants
{
    internal const string Issuer = "Inventory.Api";
    internal const string Audience = "Inventory.UI";
    internal const string RefreshCookieName = "oms-refresh";
    internal const string AuthCookiePath = $"/{ApiConstants.AuthRoute}";
    internal const string SubjectClaim = "sub";
    internal const string RoleClaim = "role";
    internal const string SessionIdClaim = "sid";
    internal const string WarehouseClaim = "warehouse";
    internal const int MinimumPasswordLength = 12;
    internal const int AccessTokenMinutes = 15;
    internal const int RefreshTokenDays = 7;
}
