using System.Security.Claims;

namespace Inventory.Api.Helpers;

/// <summary>Identify offline maintenance writes without granting any HTTP permissions.</summary>
internal sealed class OfflineAuditScope : IDisposable
{
    private readonly IHttpContextAccessor accessor;

    internal OfflineAuditScope(IServiceProvider services, string operation)
    {
        accessor = services.GetRequiredService<IHttpContextAccessor>();
        if (accessor.HttpContext != null) throw new InvalidOperationException("Offline maintenance only.");
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", operation)], "Maintenance"))
        };
    }

    public void Dispose() => accessor.HttpContext = null;
}
