# Idempotency-Key for POST

Clients retry POSTs after timeouts. Without idempotency, a retry creates a second order or charge.

## Protocol (as implemented in the ReferenceApp)
1. Client sends `Idempotency-Key: <unique per logical request>` (required on `POST /orders`; missing → 400).
2. Server scopes the key per caller + route and hashes the request body.
3. First request inserts an `InProgress` record (primary key = scoped key). A concurrent duplicate loses the INSERT race → **409** "still in progress".
4. On 2xx the server stores status code, body and `Location`; later retries with the same key and same body get the **stored response replayed** (`Idempotent-Replayed: true`).
5. Same key, different body → **422**.
6. Failure or non-2xx → record deleted so the client can retry.
7. Records expire after 24 h (TTL) and are purged by a background service.

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Idempotency/IdempotencyStore.cs#api-idempotency-store -->
```csharp
/// <summary>
/// Stores Idempotency-Key + response. The primary key on Key makes concurrent requests with the
/// same key race on INSERT: exactly one wins, the others see InProgress (409) or a replay.
/// </summary>
public sealed class IdempotencyStore(OrderingDbContext db, TimeProvider clock)
{
    private static readonly TimeSpan Ttl = TimeSpan.FromHours(24);

    public async Task<IdempotencyBeginResult> TryBeginAsync(string key, string requestHash, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var existing = await db.IdempotencyRecords.AsNoTracking().SingleOrDefaultAsync(r => r.Key == key, cancellationToken);
        if (existing is not null && existing.ExpiresAt <= now)
        {
            await db.IdempotencyRecords.Where(r => r.Key == key).ExecuteDeleteAsync(cancellationToken);
            existing = null;
        }

        if (existing is not null)
        {
            return Classify(existing, requestHash);
        }

        var record = new IdempotencyRecord
        {
            Key = key,
            RequestHash = requestHash,
            Status = IdempotencyStatus.InProgress,
            CreatedAt = now,
            ExpiresAt = now.Add(Ttl),
        };
        db.IdempotencyRecords.Add(record);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return new IdempotencyBeginResult(IdempotencyOutcome.Started, null);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Lost the race to a concurrent request with the same key.
            db.Entry(record).State = EntityState.Detached;
            var winner = await db.IdempotencyRecords.AsNoTracking().SingleAsync(r => r.Key == key, cancellationToken);
            return Classify(winner, requestHash);
        }
    }

    public Task CompleteAsync(string key, int statusCode, string? body, string? location, CancellationToken cancellationToken) =>
        db.IdempotencyRecords.Where(r => r.Key == key).ExecuteUpdateAsync(
            s => s.SetProperty(r => r.Status, IdempotencyStatus.Completed)
                .SetProperty(r => r.StatusCode, statusCode)
                .SetProperty(r => r.ResponseBody, body)
                .SetProperty(r => r.Location, location),
            cancellationToken);

    /// <summary>Failed or non-2xx attempts release the key so the client can retry.</summary>
    public Task AbandonAsync(string key, CancellationToken cancellationToken) =>
        db.IdempotencyRecords.Where(r => r.Key == key && r.Status == IdempotencyStatus.InProgress)
            .ExecuteDeleteAsync(cancellationToken);

    private static IdempotencyBeginResult Classify(IdempotencyRecord record, string requestHash)
    {
        if (!string.Equals(record.RequestHash, requestHash, StringComparison.Ordinal))
        {
            return new IdempotencyBeginResult(IdempotencyOutcome.KeyReusedWithDifferentRequest, record);
        }

        return record.Status == IdempotencyStatus.Completed
            ? new IdempotencyBeginResult(IdempotencyOutcome.Replay, record)
            : new IdempotencyBeginResult(IdempotencyOutcome.InProgress, record);
    }

    private static bool IsUniqueViolation(DbUpdateException ex) => ex.InnerException switch
    {
        PostgresException pg => pg.SqlState == PostgresErrorCodes.UniqueViolation,
        SqlException sql => sql.Number is 2627 or 2601,
        _ => false,
    };
}
```

The endpoint filter wiring is shown in skill `clean-architecture` (`use-case-services.md`); the replay test:

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Api/OrdersApiTests.cs#test-idempotency-replay -->
```csharp
[Theory]
[MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
public async Task PlaceOrder_SameIdempotencyKeyTwice_ReplaysFirstResponseAndCreatesOneOrder(DatabaseProvider provider)
{
    var app = await StartAsync(provider);
    using var client = Writer(app);
    var request = ValidRequest();

    var first = await PostOrderAsync(client, request, "key-1");
    var second = await PostOrderAsync(client, request, "key-1");

    second.StatusCode.ShouldBe(HttpStatusCode.Created);
    second.Headers.GetValues("Idempotent-Replayed").ShouldBe(["true"]);
    (await ReadAsync<OrderDto>(second)).Id.ShouldBe((await ReadAsync<OrderDto>(first)).Id);
    (await WithDbAsync(app, db => db.Orders.CountAsync(Ct))).ShouldBe(1);
}
```

## Recommendations
- [Convention] Use a unique constraint (DB primary key or Redis `SET NX`) to arbitrate concurrent duplicates; never check-then-insert without one.
- [Convention] Scope keys per authenticated caller so one client cannot read another's stored response.
- [Convention] Store the response only for success; release the key on failure.
- [Convention] Give records a TTL and purge them.
- [Opinion] Store records in the service database (same transaction scope as the business write is possible). Alternative: Redis with `SET NX PX` when the API has no database or needs lower latency; accept that Redis loss allows a duplicate.

## Pitfalls
- [Convention] Caching only the status code and returning a fresh body on replay confuses clients.
- [Convention] Generating the key on the server defeats the purpose; it must come from the client per logical operation.
- [Convention] Outbound calls (payment gateway) need their own idempotency key (ReferenceApp sends the order id).

## Sources
- [IETF draft: The Idempotency-Key HTTP Header Field](https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/) — 2026-11-23
- [RFC 9110 §9.2.2 Idempotent methods](https://www.rfc-editor.org/rfc/rfc9110#name-idempotent-methods) — 2026-11-23
- [Microsoft REST API Guidelines: repeatable requests](https://github.com/microsoft/api-guidelines/blob/vNext/azure/Guidelines.md#repeatability-of-requests) — 2026-11-23
- [Filters in Minimal API apps](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/min-api-filters) — 2026-11-23
