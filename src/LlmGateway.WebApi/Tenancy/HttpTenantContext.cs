using LlmGateway.Application.Abstractions.Tenancy;

namespace LlmGateway.WebApi.Tenancy;

/// <summary>
/// Resolves the tenant from the <c>X-Tenant-Id</c> header.
/// Placeholder: replace with API-key or JWT authentication before exposing the gateway.
/// </summary>
internal sealed class HttpTenantContext(IHttpContextAccessor httpContextAccessor) : ITenantContext
{
    public const string HeaderName = "X-Tenant-Id";

    public Guid? TenantId => Resolve(httpContextAccessor.HttpContext);

    public static Guid? Resolve(HttpContext? context) =>
        context?.Request.Headers.TryGetValue(HeaderName, out var value) == true
        && Guid.TryParse(value, out var tenantId)
            ? tenantId
            : null;
}
