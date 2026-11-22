using System.Threading.RateLimiting;

namespace ReferenceApp.Api.RateLimiting;

public static class RateLimitingSetup
{
    public const string PerCallerPolicy = "per-caller";

    // <snippet:api-rate-limiting>
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var permitPerMinute = configuration.GetValue("RateLimiting:PermitPerMinute", 120);
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy(PerCallerPolicy, ctx => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: ctx.User.FindFirst("oid")?.Value
                    ?? ctx.User.FindFirst("sub")?.Value
                    ?? ctx.Connection.RemoteIpAddress?.ToString()
                    ?? "anonymous",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }));
        });
        return services;
    }
    // </snippet:api-rate-limiting>
}
