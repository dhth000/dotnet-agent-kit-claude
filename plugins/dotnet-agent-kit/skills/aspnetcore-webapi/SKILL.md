---
name: aspnetcore-webapi
description: "Build and change ASP.NET Core REST APIs (Minimal APIs or controllers) on .NET 10: resource design and status codes, DTOs, built-in validation (400), RFC 9457 ProblemDetails, API versioning, OpenAPI, rate limiting, health checks, Options/DI wiring, Idempotency-Key, resilient HttpClient. USE FOR: adding or modifying endpoints, error handling middleware, validation responses, versioning, OpenAPI metadata, 429/health endpoints, options validation, typed HTTP clients with retries/timeouts, duplicate resources created when clients retry a POST. DO NOT USE FOR: authentication/authorization (use aspnetcore-auth), EF Core queries (use efcore), caching (use redis-caching), project layering (use clean-architecture), integration tests of endpoints (use integration-testing)."
license: MIT
user-invocable: false
metadata:
  status: stable
  sources: "SRC_MS/plugins/dotnet-aspnetcore/skills/dotnet-webapi/SKILL.md ; SRC_AARON/skills/microsoft-extensions-dependency-injection/** (host-specific integration removed) ; SRC_AARON/skills/microsoft-extensions-configuration/** ; SRC_AARON/skills/csharp-api-design/SKILL.md (compatibility/versioning parts) (snapshot 2026-11-23)"
---
# ASP.NET Core Web API

Always-on constraints: rule `api.md` (and `security.md`). Examples are from the ReferenceApp (`src/ReferenceApp.Api`).

## When to use
- Adding or changing an endpoint, request/response DTO, or route.
- Making errors consistent (ProblemDetails), validation responses (400), versioning, OpenAPI.
- Adding rate limiting, health checks, Options binding, outbound HTTP clients, idempotent POST.

## Workflow: add an endpoint
1. Detect the existing style (Minimal APIs `Map*` vs controllers `[ApiController]`); never mix. New projects: Minimal APIs.
2. Define request/response `sealed record` DTOs; request properties validated with DataAnnotations (nullable + `[Required]` for value types).
3. Add the handler to the resource's endpoint group: typed results (`Results<Ok<T>, NotFound>`), `CancellationToken`, one application-service call.
4. Add authorization (`RequireAuthorization(policy)`; skill `aspnetcore-auth`), rate limiting policy, OpenAPI name/tags/`ProducesProblem`.
5. POST that creates something with side effects → `Idempotency-Key` filter.
6. Integration test: happy path + 400 + 401/403 + 404/409 (skill `integration-testing`).
7. `dotnet build` with zero warnings; check `/openapi/v1.json`.

Endpoint group with versioning, auth, rate limiting and idempotency:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Endpoints/OrdersEndpoints.cs#api-endpoint-group -->
```csharp
public static IEndpointRouteBuilder MapOrdersEndpoints(this IEndpointRouteBuilder app)
{
    var versions = app.NewApiVersionSet()
        .HasApiVersion(new ApiVersion(1, 0))
        .ReportApiVersions()
        .Build();

    var orders = app.MapGroup("/api/v{version:apiVersion}/orders")
        .WithApiVersionSet(versions)
        .WithTags("Orders")
        .RequireRateLimiting(RateLimitingSetup.PerCallerPolicy);

    orders.MapPost("/", PlaceOrderAsync)
        .WithName("PlaceOrder")
        .RequireAuthorization(Policies.OrdersWrite)
        .AddEndpointFilter<IdempotencyFilter>()
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

    orders.MapGet("/{id:guid}", GetOrderAsync)
        .WithName("GetOrder")
        .RequireAuthorization(Policies.OrdersRead);

    orders.MapGet("/", ListOrdersAsync)
        .WithName("ListOrders")
        .RequireAuthorization(Policies.OrdersRead);

    // Non-CRUD state change modelled as a sub-resource action on POST.
    orders.MapPost("/{id:guid}/cancel", CancelOrderAsync)
        .WithName("CancelOrder")
        .ProducesProblem(StatusCodes.Status409Conflict);

    return app;
}
```

Thin handlers (one service call, typed results):

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Endpoints/OrdersEndpoints.cs#api-thin-endpoint -->
```csharp
internal static async Task<Created<OrderDto>> PlaceOrderAsync(
    PlaceOrderRequest request, OrderService orders, CancellationToken cancellationToken)
{
    var order = await orders.PlaceOrderAsync(request.ToInput(), cancellationToken);
    return TypedResults.Created($"/api/v1/orders/{order.Id}", order);
}

internal static async Task<Results<Ok<OrderDto>, NotFound>> GetOrderAsync(
    Guid id, OrderService orders, CancellationToken cancellationToken)
{
    var order = await orders.GetOrderAsync(id, cancellationToken);
    return order is null ? TypedResults.NotFound() : TypedResults.Ok(order);
}
```

## Decision tree: status code
- Created a resource → 201 + `Location`. Accepted for async processing → 202 + status URL.
- Input fails validation → 400 `ValidationProblemDetails` (Team choice: 400, never 422, for validation).
- Not authenticated → 401; authenticated but not allowed → 403; resource hidden from caller → 404.
- State conflict (paid order cannot be cancelled, concurrency token mismatch, idempotency key in progress) → 409.
- Same idempotency key with a different body → 422.
- Throttled → 429 (+ `Retry-After` when known). Unexpected → 500 ProblemDetails without details.

## Recommendations
- [Official] Use `TypedResults` with explicit `Results<...>` return types so OpenAPI metadata is inferred.
- [Official] Use the built-in OpenAPI generator (`Microsoft.AspNetCore.OpenApi`); with `Asp.Versioning.OpenApi` one document per version (`MapOpenApi().WithDocumentPerVersion()`).
- [Official] Serialize enums as strings (`JsonStringEnumConverter`) and use `DateTimeOffset` for instants.
- [Official] Register validation with `builder.Services.AddValidation()` (.NET 10 Minimal APIs); MVC `[ApiController]` validates automatically.
- [Convention] Organize Minimal APIs as one static `Map<Resource>Endpoints` extension per resource.
- [Opinion] Application services injected as concrete classes. Alternative: an interface per service (as the SRC_MS skill prescribes) when you decorate or mock them; integration tests make mocks unnecessary in most APIs.
- [Opinion] Expose OpenAPI only where configured (`OpenApi:Enabled`). Alternative: always expose the JSON document but never the interactive UI in production.

## Pitfalls
- [Official] `TypedResults.Ok(x)` and `TypedResults.NotFound()` in a ternary without an explicit `Results<...>` return type do not compile (no common type).
- [Official] `[Required]` on a non-nullable value type (`Guid`, `int`) never fails; use `Guid?` + `[Required]`.
- [Official] Returning `ex.Message` or stack traces in error bodies leaks internals; map known exceptions in `IExceptionHandler`.
- [Official] `new HttpClient()` per call exhausts sockets; a static client without `PooledConnectionLifetime` misses DNS changes.
- [Convention] try/catch in every endpoint duplicates mapping logic and usually swallows the stack trace.
- [Convention] Adding Swashbuckle to new .NET 9+ projects; the built-in generator covers the need.

## References
| Topic | File |
|---|---|
| Endpoints, DTOs, OpenAPI | [references/endpoints-openapi.md](references/endpoints-openapi.md) |
| ProblemDetails and exception handling | [references/problem-details.md](references/problem-details.md) |
| API versioning and compatibility | [references/versioning.md](references/versioning.md) |
| Validation (built-in, FluentValidation optional) | [references/validation.md](references/validation.md) |
| Rate limiting and health checks | [references/rate-limiting-health-checks.md](references/rate-limiting-health-checks.md) |
| Options pattern and DI composition | [references/options-and-di.md](references/options-and-di.md) |
| Idempotency-Key for POST | [references/idempotency-key.md](references/idempotency-key.md) |
| IHttpClientFactory, typed clients, resilience | [references/resilient-httpclient.md](references/resilient-httpclient.md) |

## Evidence
Sources at the end of each reference. A/B results: `docs/eval-results.md#aspnetcore-webapi`.

## Project overlay
If `.dotnet-agent-kit/overlays/aspnetcore-webapi.md` exists in the target repository, read it and apply it on top of this skill (e.g. house route prefixes, error codes). Overlays never relax rule `security.md`.
