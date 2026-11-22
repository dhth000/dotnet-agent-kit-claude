---
paths:
  - "**/*Consumer*.cs"
  - "**/*Saga*.cs"
  - "**/*StateMachine*.cs"
  - "**/Contracts/**"
---
# Messaging (MassTransit)

Labels as in `csharp-style.md`.

## Delivery semantics
- [Official] Assume at-least-once delivery: every consumer and saga transition must be idempotent (state check, unique key, or inbox dedup).
- [Official] Publish from a database write path only through the transactional outbox (`AddEntityFrameworkOutbox` + `UseBusOutbox()`); never publish before/after `SaveChangesAsync` as a separate step.
- [Official] Use the EF Core inbox (`UseEntityFrameworkOutbox<TDbContext>(context)` on receive endpoints) when a consumer writes to the database.
- [Official] Configure retry explicitly per endpoint (`UseMessageRetry`), and ignore exceptions that cannot succeed on retry (business rule violations).
- [Official] Delayed redelivery needs broker support (RabbitMQ delayed-exchange plugin or a scheduler); enable it only where available.
- [Convention] Faulted messages land in `_error` queues; monitor them and have a replay procedure.
- [Convention] External calls from consumers carry an idempotency key (e.g. the message's business id) so retries cannot duplicate side effects.

## Contracts
- [Convention] Messages are immutable `record` types in a dedicated `*.Contracts` project with no dependencies.
- [Convention] Evolve contracts additively: add optional members only; never rename, remove or change the type of an existing member. Breaking change = new message type.
- [Convention] Messages carry identifiers and facts, not entities or EF types.

## Sagas
- [Official] Saga state uses optimistic concurrency (row version) or pessimistic locking; concurrent events for one instance must not be lost.
- [Official] Every event has explicit handling in every state it can arrive in (`Ignore(...)` for duplicates, `OnMissingInstance` for late events).

## Licensing
- [Team choice] MassTransit v8 (Apache-2.0) by default; v9+ requires a commercial license. Reason: no license key needed in CI; revisit before v8 maintenance ends.

Details: skill `masstransit`.

## Sources
- [MassTransit consumers](https://masstransit.io/documentation/concepts/consumers) — 8.5 — 2026-11-23
- [Exceptions, retry and redelivery](https://masstransit.io/documentation/concepts/exceptions) — 8.5 — 2026-11-23
- [Transactional outbox](https://masstransit.io/documentation/patterns/transactional-outbox) — 8.5 — 2026-11-23
- [Saga state machines](https://masstransit.io/documentation/patterns/saga/state-machine) — 8.5 — 2026-11-23
- [Message contracts / versioning](https://masstransit.io/documentation/concepts/messages) — 8.5 — 2026-11-23
- [Announcing MassTransit v9 (licensing)](https://masstransit.io/introduction/v9-announcement) — 2026-11-23
- [Idempotent message processing (.NET microservices guide)](https://learn.microsoft.com/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events) — 2026-11-23
