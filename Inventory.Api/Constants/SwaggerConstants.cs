namespace Inventory.Api.Constants;

internal static class SwaggerConstants
{
    internal const string Version = ApiConstants.Version;
    internal const string Title = "Inventory API";
    internal const string Description = "AI-driven multi-warehouse inventory management API.";
    internal const string BearerScheme = "Bearer";
    internal const string BearerFormat = "JWT";
    internal const string BearerDescription = "Enter a valid JWT bearer token.";
    internal const string AuthorizationHeader = "Authorization";
    internal const string Endpoint = $"/swagger/{ApiConstants.Version}/swagger.json";
}
