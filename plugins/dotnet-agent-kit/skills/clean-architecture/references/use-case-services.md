# Use cases as application services

CQRS is not used in this kit. A use case is a method on a plain application service, called directly by an endpoint or a message consumer.

## Shape
- Constructor-injected ports + `TimeProvider` + logger.
- Method takes an input record and `CancellationToken`; returns a DTO (never an entity).
- Steps: load aggregate(s) → call domain behaviour → publish integration events (outbox) → `SaveChangesAsync` once → invalidate caches → map to DTO.
- Reads in the same service use `AsNoTracking()` + projection (see skill `efcore`).

Idempotent use case invoked by a consumer:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Application/Orders/OrderService.cs#app-idempotent-mark-paid -->
```csharp
/// <summary>Safe to call more than once for the same order (at-least-once delivery).</summary>
public async Task<bool> MarkPaidAsync(Guid id, CancellationToken cancellationToken)
{
    var order = await db.Orders.SingleOrDefaultAsync(o => o.Id == id, cancellationToken)
        ?? throw new OrderNotFoundException(id);

    if (!order.MarkPaid())
    {
        LogDuplicatePayment(logger, id);
        return false;
    }

    await db.SaveChangesAsync(cancellationToken);
    await cache.RemoveAsync(CacheKeys.Order(id), cancellationToken);
    return true;
}
```

## Transaction boundary
- One `SaveChangesAsync` commits all tracked changes **and** outbox messages atomically; no explicit transaction needed.
- If a use case truly needs several `SaveChangesAsync` calls, wrap them with the execution-strategy helper (skill `efcore`, `concurrency-and-transactions.md`).
- Never call HTTP or wait for a broker inside the transaction; publish via the outbox and react asynchronously.

## Cross-cutting concerns without a mediator
| Concern | Mechanism | ReferenceApp |
|---|---|---|
| Input validation | Minimal API validation / endpoint filter | `AddValidation()` |
| Idempotency of creates | Endpoint filter | `IdempotencyFilter` |
| Error → HTTP mapping | `IExceptionHandler` | `ApiExceptionHandler` |
| Retry, inbox, outbox for messages | MassTransit middleware | `AddConfigureEndpointsCallback` |
| Logging/metrics around a service | DI decorator class implementing the same interface, registered by hand | — |

Endpoint filter used as a cross-cutting concern:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Idempotency/IdempotencyFilter.cs#api-idempotency-filter -->
```csharp
internal sealed class IdempotencyFilter(IdempotencyStore store, IOptions<JsonOptions> json) : IEndpointFilter
{
    public const string HeaderName = "Idempotency-Key";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var header = http.Request.Headers[HeaderName].ToString();
        if (string.IsNullOrWhiteSpace(header) || header.Length > 100)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Missing or invalid Idempotency-Key header",
                detail: "Send a unique key (at most 100 characters) per logical create request.");
        }

        // Scope keys per caller so one client can never replay another client's response.
        var caller = http.User.FindFirst("oid")?.Value ?? http.User.FindFirst("sub")?.Value ?? "anonymous";
        var key = $"{caller}:{http.Request.Path}:{header}";
        var body = context.Arguments.OfType<IIdempotentRequest>().FirstOrDefault();
        var hash = Convert.ToHexString(SHA256.HashData(
            JsonSerializer.SerializeToUtf8Bytes(body, body?.GetType() ?? typeof(object), json.Value.SerializerOptions)));

        var begin = await store.TryBeginAsync(key, hash, http.RequestAborted);
        switch (begin.Outcome)
        {
            case IdempotencyOutcome.Replay:
                http.Response.Headers["Idempotent-Replayed"] = "true";
                if (begin.Existing!.Location is { } location)
                {
                    http.Response.Headers.Location = location;
                }

                return Results.Text(begin.Existing.ResponseBody ?? string.Empty, "application/json", Encoding.UTF8, begin.Existing.StatusCode);
            case IdempotencyOutcome.InProgress:
                return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: "A request with this Idempotency-Key is still in progress");
            case IdempotencyOutcome.KeyReusedWithDifferentRequest:
                return TypedResults.Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: "Idempotency-Key was reused with a different request body");
        }

        try
        {
            var result = await next(context);
            if (result is IStatusCodeHttpResult { StatusCode: >= 200 and < 300 } success && result is IValueHttpResult value)
            {
                var location = result.GetType().GetProperty("Location")?.GetValue(result) as string;
                var responseJson = JsonSerializer.Serialize(value.Value, json.Value.SerializerOptions);
                await store.CompleteAsync(key, success.StatusCode!.Value, responseJson, location, CancellationToken.None);
            }
            else
            {
                await store.AbandonAsync(key, CancellationToken.None);
            }

            return result;
        }
        catch
        {
            // Release the key so the client can retry after a failure.
            await store.AbandonAsync(key, CancellationToken.None);
            throw;
        }
    }
}
```

## Recommendations
- [Team choice] No mediator/dispatcher library and no "request handler per class" convention. Reason: same behaviour with fewer moving parts; filters and middleware already exist at each entry point.
- [Convention] Keep services cohesive per aggregate or feature; split when a class mixes unrelated aggregates, not by an arbitrary method count.
- [Convention] Consumers and endpoints contain no business logic; both call the same service method.
- [Opinion] Expose services as concrete classes registered in DI. Alternative: an interface per service when you need a decorator or multiple implementations.

## Pitfalls
- [Convention] Calling `SaveChangesAsync` inside a loop per item turns one use case into many transactions.
- [Convention] Publishing with `IBus` (not the scoped `IPublishEndpoint`) bypasses the bus outbox.
- [Convention] Catching all exceptions in the service and returning `null` hides failures from the global handler.

## Sources
- [Implement the application layer (microservices guide)](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-application-layer-implementation-web-api) — 2026-11-23
- [Filters in Minimal API apps](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/min-api-filters) — ASP.NET Core 10 — 2026-11-23
- [Handle errors in ASP.NET Core (IExceptionHandler)](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling) — 2026-11-23
- [Transactions (EF Core: SaveChanges is transactional)](https://learn.microsoft.com/ef/core/saving/transactions) — EF Core 10 — 2026-11-23
- [MassTransit transactional outbox](https://masstransit.io/documentation/patterns/transactional-outbox) — 8.5 — 2026-11-23
