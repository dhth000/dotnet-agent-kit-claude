# Concurrency tokens and transactions

## Optimistic concurrency
Each aggregate edited by more than one actor has a token; EF adds it to the `WHERE` of `UPDATE`/`DELETE` and throws `DbUpdateConcurrencyException` when 0 rows match. Provider-specific mapping is in `postgresql.md` (xmin) and `sqlserver.md` (rowversion). The behaviour is proven against both real databases:

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Persistence/PersistenceTests.cs#test-concurrency-conflict -->
```csharp
[Theory]
[MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
public async Task SaveChanges_StaleOrder_ThrowsDbUpdateConcurrencyException(DatabaseProvider provider)
{
    var app = await StartAsync(provider);
    var orderId = await SeedOrderAsync(app);
    await using var scope1 = app.Services.CreateAsyncScope();
    await using var scope2 = app.Services.CreateAsyncScope();
    var db1 = scope1.ServiceProvider.GetRequiredService<OrderingDbContext>();
    var db2 = scope2.ServiceProvider.GetRequiredService<OrderingDbContext>();
    var first = await db1.Orders.SingleAsync(o => o.Id == orderId, Ct);
    var second = await db2.Orders.SingleAsync(o => o.Id == orderId, Ct);

    first.MarkPaid();
    await db1.SaveChangesAsync(Ct);
    second.Cancel(app.Clock.GetUtcNow());

    await Should.ThrowAsync<DbUpdateConcurrencyException>(() => db2.SaveChangesAsync(Ct));
}
```

## Handling a conflict
| Situation | Handling |
|---|---|
| User edit (HTTP) | Return 409 ProblemDetails; client reloads and retries (ReferenceApp `ApiExceptionHandler`) |
| Message consumer | Let MassTransit retry the message: the next attempt reloads fresh state |
| Idempotent domain op | Re-read, re-apply, save (bounded retries) |

## Transactions
- One `SaveChangesAsync` = one transaction (including outbox rows). Prefer it.
- Multiple saves that must be atomic → explicit transaction **inside** the execution strategy (`sqlserver.md`).
- Never call HTTP or wait on a broker while a transaction is open; use the outbox.
- `ExecuteUpdate/ExecuteDelete` run immediately in their own statement; include them in an explicit transaction if they must commit with tracked changes.

## Recommendations
- [Official] Add a concurrency token to aggregates updated concurrently (API edits, consumers, jobs).
- [Official] Map `DbUpdateConcurrencyException` to 409 at the API boundary; never retry user edits silently.
- [Official] Keep transactions short; no user interaction or remote calls inside.
- [Official] With retry strategies, make the transactional unit idempotent (it may run twice).
- [Convention] Use `IsolationLevel.Serializable` only with a measured need; prefer optimistic concurrency.

## Pitfalls
- [Official] `ExecuteUpdateAsync` ignores concurrency tokens unless you add them to the `Where` yourself.
- [Official] Catching `DbUpdateConcurrencyException` and calling `SaveChanges` again without reloading overwrites the other writer (last-write-wins by accident).
- [Official] `TransactionScope` with async code needs `TransactionScopeAsyncFlowOption.Enabled`; prefer `Database.BeginTransactionAsync`.

## Sources
- [Handling concurrency conflicts](https://learn.microsoft.com/ef/core/saving/concurrency) — EF Core 10 — 2026-11-23
- [Using transactions](https://learn.microsoft.com/ef/core/saving/transactions) — 2026-11-23
- [Connection resiliency: execution strategies and transactions](https://learn.microsoft.com/ef/core/miscellaneous/connection-resiliency#execution-strategies-and-transactions) — 2026-11-23
- [ExecuteUpdate and ExecuteDelete](https://learn.microsoft.com/ef/core/saving/execute-insert-update-delete) — 2026-11-23
- Port: SRC_AARON/skills/efcore-patterns/SKILL.md (Pattern 4 ExecutionStrategy, Pattern 5 bulk operations) (snapshot 2026-11-23)
