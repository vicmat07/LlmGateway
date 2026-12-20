using System.Threading.RateLimiting;
using LlmGateway.WebApi.Tenancy;
using Microsoft.AspNetCore.Mvc;

namespace LlmGateway.WebApi.RateLimiting;

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public int PermitLimitPerMinute { get; set; } = 60;
}

internal static class RateLimitingExtensions
{
    public const string PerTenantPolicy = "per-tenant";

    /// <summary>
    /// Fixed-window request limit partitioned by tenant. Next step: read each tenant's
    /// <c>RateLimitPolicy</c> (requests and tokens per minute) and back it with a distributed store.
    /// </summary>
    public static IServiceCollection AddPerTenantRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(RateLimitingOptions.SectionName).Get<RateLimitingOptions>() ?? new RateLimitingOptions();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
                }

                await context.HttpContext.Response.WriteAsJsonAsync(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "RateLimit.Exceeded",
                        Detail = "The tenant exceeded its request rate limit.",
                    },
                    cancellationToken);
            };

            limiter.AddPolicy(PerTenantPolicy, httpContext =>
            {
                var partitionKey = HttpTenantContext.Resolve(httpContext)?.ToString()
                    ?? httpContext.Connection.RemoteIpAddress?.ToString()
                    ?? "anonymous";

                return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = options.PermitLimitPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                });
            });
        });

        return services;
    }
}
