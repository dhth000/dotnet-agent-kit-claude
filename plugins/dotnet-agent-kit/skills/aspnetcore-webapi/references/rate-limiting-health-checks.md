# Rate limiting and health checks

## Rate limiting
Partition by caller identity (Entra `oid`, JWT `sub`), fall back to IP for anonymous traffic:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/RateLimiting/RateLimitingSetup.cs#api-rate-limiting -->
```csharp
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
```

`app.UseRateLimiter()` runs after authentication so the user is known; groups opt in with `RequireRateLimiting(policy)`.

## Health checks

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Program.cs#api-health-checks-setup -->
```csharp
builder.Services.AddHealthChecks()
    .AddDbContextCheck<OrderingDbContext>(tags: ["ready"]); // MassTransit adds its bus check with the "ready" tag
```

- `/health/live`: process is up (no dependency checks) → used for restarts.
- `/health/ready`: database + message bus reachable → used for load-balancer routing.

## Recommendations
- [Official] Set `RejectionStatusCode = 429`; rejected responses become ProblemDetails via `UseStatusCodePages`.
- [Official] Use a `QueueLimit` of 0 for APIs unless queuing latency is acceptable.
- [Official] Separate liveness from readiness; liveness must not depend on downstream services.
- [Official] Health endpoints are `AllowAnonymous()` deliberately and return no sensitive detail.
- [Convention] Configure limits from configuration so tests and environments can tune them.

## Pitfalls
- [Official] Partitioning by IP behind a proxy without forwarded headers puts every client in one bucket.
- [Convention] Liveness checks that hit the database restart healthy pods during a DB outage, amplifying it.
- [Convention] Rate limiter placed before authentication cannot partition per user.

## Sources
- [Rate limiting middleware](https://learn.microsoft.com/aspnet/core/performance/rate-limit) — ASP.NET Core 10 — 2026-11-23
- [Health checks](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks) — ASP.NET Core 10 — 2026-11-23
- [Configure ASP.NET Core to work with proxy servers (forwarded headers)](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer) — 2026-11-23
- [OWASP API4:2023 Unrestricted Resource Consumption](https://owasp.org/API-Security/editions/2023/en/0xa4-unrestricted-resource-consumption/) — 2026-11-23
