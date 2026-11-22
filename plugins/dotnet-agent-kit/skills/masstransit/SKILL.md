---
name: masstransit
description: "Reliable messaging with MassTransit 8 on RabbitMQ (notes for Azure Service Bus): bus setup and topology, consumers with explicit retry/redelivery, EF Core transactional outbox and inbox, idempotent consumers, saga state machines with EF Core persistence and optimistic concurrency, wire-compatible message contracts, correlation/observability, test harness. Includes licensing (v8 Apache-2.0 vs v9 commercial). USE FOR: publishing events after saving data, duplicate or lost messages, retries and error queues, writing consumers or sagas, contract versioning, MassTransit test harness. DO NOT USE FOR: Redis locks/caching (use redis-caching), EF Core mapping of business entities (use efcore), HTTP idempotency (use aspnetcore-webapi), Testcontainers wiring (use integration-testing)."
license: MIT
user-invocable: false
metadata:
  status: stable
  sources: "New content; contract evolution informed by SRC_AARON/skills/csharp-api-design/SKILL.md (wire compatibility) (snapshot 2026-11-23)"
---
# MassTransit messaging

Always-on constraints: rule `messaging.md`. Examples: `src/ReferenceApp.Infrastructure/Messaging`.

## Licensing (verified 2026-11-23)
- **MassTransit v8** (8.5.x): Apache-2.0, free. Official announcement: security patches/community support through 2026, end of official maintenance "after 2026". Supports .NET 10.
- **MassTransit v9+**: commercial license (Massient); a license is required for production use.
- This kit's ReferenceApp pins **8.5.12** (CI needs no license). Before upgrading to v9, obtain a license; before v8 maintenance ends, plan the decision (license v9 or migrate). Recorded in `docs/open-decisions.md`.

## When to use
- Publishing integration events from a write path; consuming them in another service.
- Messages are duplicated, lost, stuck in `_error` queues, or retried forever.
- Writing a consumer or saga state machine; persisting saga state.
- Evolving a message contract without breaking running consumers.

## Workflow: publish an event reliably
1. Add/extend an immutable record in `*.Contracts` (additive only).
2. In the application service: change the aggregate, `PublishAsync` through the port (scoped `IPublishEndpoint` → bus outbox), then one `SaveChangesAsync`.
3. Ensure `AddEntityFrameworkOutbox<TDbContext>(o => o.UseBusOutbox())` and the outbox/inbox entities are in the model + migration.
4. Consumer side: inbox (`UseEntityFrameworkOutbox`) + idempotent handler + explicit retry.
5. Test: harness test for the consumer/saga; one end-to-end test through the real broker.

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Messaging/MessagingExtensions.cs#masstransit-setup -->
```csharp
services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();

    x.AddEntityFrameworkOutbox<OrderingDbContext>(o =>
    {
        if (database.Provider == DatabaseProvider.PostgreSql)
        {
            o.UsePostgres();
        }
        else
        {
            o.UseSqlServer();
        }

        o.UseBusOutbox(); // publishes from the API write path go through the outbox
        o.QueryDelay = TimeSpan.FromSeconds(1);
        o.DuplicateDetectionWindow = TimeSpan.FromMinutes(30);
    });

    x.AddConfigureEndpointsCallback((context, _, endpoint) =>
    {
        if (messaging.UseDelayedRedelivery)
        {
            endpoint.UseDelayedRedelivery(r => r.Intervals(
                TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15)));
        }

        endpoint.UseMessageRetry(r =>
        {
            r.Exponential(5, TimeSpan.FromMilliseconds(200), TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(200));
            r.Ignore<DomainException>(); // business rule failures will not succeed on retry
        });

        // Inbox (dedup by MessageId) + outbox for messages published by consumers.
        endpoint.UseEntityFrameworkOutbox<OrderingDbContext>(context);
    });

    x.AddConsumer<PaymentRequestedConsumer>();
    x.AddConsumer<PaymentCompletedConsumer>();
    x.AddSagaStateMachine<OrderStateMachine, OrderState>()
        .EntityFrameworkRepository(r =>
        {
            r.ConcurrencyMode = ConcurrencyMode.Optimistic;
            r.ExistingDbContext<OrderingDbContext>();
            if (database.Provider == DatabaseProvider.PostgreSql)
            {
                r.UsePostgres();
            }
            else
            {
                r.UseSqlServer();
            }
        });

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(new Uri(messaging.RabbitMqUri));
        cfg.ConfigureEndpoints(context);
    });
});
```

## Decision tree: duplicate-safe consumer
- Consumer writes to the same database → EF inbox (dedup by `MessageId`) **and** an idempotent domain operation (state check).
- Consumer calls an external API → pass an idempotency key derived from the message's business id.
- Consumer only reads/forwards → idempotent by nature; still no side effects outside the outbox.

## Recommendations
- [Official] Use the EF Core transactional outbox for publishes from the write path (`UseBusOutbox`).
- [Official] Use the EF inbox on endpoints whose consumers write to the database.
- [Official] Configure `UseMessageRetry` explicitly (exponential/intervals) and ignore non-transient exceptions (business rule violations).
- [Official] Use delayed redelivery only when the transport supports it (RabbitMQ delayed-exchange plugin, Azure Service Bus scheduling).
- [Official] Saga repositories use optimistic concurrency with a row version, plus message retry for concurrency conflicts.
- [Convention] Kebab-case endpoint names (`SetKebabCaseEndpointNameFormatter`) and `ConfigureEndpoints(context)` instead of hand-wired queues.

## Pitfalls
- [Official] `IBus.Publish` (or a singleton publish endpoint) inside a request bypasses the bus outbox: the message can be sent even if the transaction rolls back.
- [Official] Publishing before `SaveChangesAsync` without an outbox → dual write (message without data or data without message).
- [Official] A saga event not handled in the current state faults (`UnhandledEventException`); declare `Ignore(...)` for expected duplicates.
- [Convention] Infinite immediate retries for poison messages block the queue; bound retries and let them fault to `_error`.
- [Convention] Renaming/moving a message type changes its message URN; existing consumers stop receiving it.

## References
| Topic | File |
|---|---|
| Bus configuration, transports, topology | [references/setup-and-topology.md](references/setup-and-topology.md) |
| Consumers, retry, redelivery, faults | [references/consumers-retry-redelivery.md](references/consumers-retry-redelivery.md) |
| EF Core transactional outbox and inbox | [references/outbox-inbox.md](references/outbox-inbox.md) |
| Idempotent consumers | [references/idempotent-consumers.md](references/idempotent-consumers.md) |
| Saga state machines and persistence | [references/saga-state-machine.md](references/saga-state-machine.md) |
| Message contracts and wire compatibility | [references/message-contracts.md](references/message-contracts.md) |
| Correlation and observability | [references/observability.md](references/observability.md) |

## Evidence
Sources at the end of each reference. A/B results: `docs/eval-results.md#masstransit`.

## Project overlay
If `.dotnet-agent-kit/overlays/masstransit.md` exists in the target repository, read it and apply it on top of this skill (e.g. transport, naming, retry policy). Overlays never relax rule `security.md`.
