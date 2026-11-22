# ABP distributed event bus vs MassTransit

| Aspect | ABP distributed event bus | MassTransit (core kit) |
|---|---|---|
| API | `IDistributedEventBus.PublishAsync`, `IDistributedEventHandler<T>` | `IPublishEndpoint`, `IConsumer<T>` |
| Transports | RabbitMQ, Azure Service Bus, Kafka, Rebus (official packages) | RabbitMQ, Azure Service Bus, others |
| Outbox/inbox | `AbpDistributedEventBusOptions.Outboxes/Inboxes` + `IHasEventOutbox`/`IHasEventInbox` on the DbContext, `ConfigureEventOutbox()`/`ConfigureEventInbox()` | EF Core transactional outbox/inbox |
| Sagas/state machines | not provided | built in |
| Integration with ABP UoW, multi-tenancy, auditing | native | manual |
| License | LGPL-3.0 (ABP framework) | v8 Apache-2.0, v9+ commercial |

No official ABP–MassTransit integration is documented (2026-11-23).

<!-- external-snippet: https://abp.io/docs/latest/framework/infrastructure/event-bus/distributed (not compiled in ReferenceApp) -->
```csharp
Configure<AbpDistributedEventBusOptions>(options =>
{
    options.Outboxes.Configure(config => config.UseDbContext<MyProjectDbContext>());
    options.Inboxes.Configure(config => config.UseDbContext<MyProjectDbContext>());
});
```

## Decision
- [Team choice] Default to ABP's event bus with outbox + inbox inside ABP solutions. Reason: participates in ABP's unit of work and tenancy automatically.
- [Opinion] Add MassTransit only when you need sagas, request/response or routing features ABP lacks. Alternative: model long-running processes as explicit state in an aggregate driven by ABP events.

## Recommendations
- [Official] Enable outbox and inbox for events published from database write paths.
- [Official] Event types (ETOs) are immutable, serializable, and versioned additively (same rules as `messaging.md`).
- [Convention] Handlers are idempotent; the inbox reduces but does not remove duplicate risk.

## Pitfalls
- [Convention] Running both ABP's bus and MassTransit against the same broker vhost with overlapping names.
- [Official] Publishing distributed events without the outbox sends them even when the UoW rolls back.

## Sources
- [Distributed event bus](https://abp.io/docs/latest/framework/infrastructure/event-bus/distributed) — 10.7 — 2026-11-23
- [ABP license (LGPL-3.0)](https://github.com/abpframework/abp/blob/dev/LICENSE.md) — 2026-11-23
- [MassTransit v9 announcement](https://masstransit.io/introduction/v9-announcement) — 2026-11-23
