# Setup and topology

## Registration (ReferenceApp)
`AddMassTransit` registers consumers/sagas, the EF outbox, an endpoints callback (retry, inbox) and the transport; see `masstransit-setup` in SKILL.md. Connection: `Messaging:RabbitMqUri` (`amqp://user:pass@host:5672/vhost`, credentials from secrets).

## RabbitMQ topology (what MassTransit creates)
- **Publish**: one fanout exchange per message type (`ReferenceApp.Contracts.Orders:OrderPlaced`).
- **Receive endpoint**: a queue + exchange with the endpoint name (`payment-completed`, `order-state`), bound to the message-type exchanges of the messages it consumes.
- **Errors**: `<queue>_error` (faulted after retries), `<queue>_skipped` (no consumer for the message type).
- Isolation: use one virtual host per environment/application set.

## Azure Service Bus differences
- Topics per message type, subscriptions per endpoint; sessions for ordered processing.
- Native scheduling → delayed redelivery and scheduled messages work without plugins.
- Message size and lock duration limits; long consumers need lock renewal (`MaxAutoRenewDuration`).
- Use `UsingAzureServiceBus` with managed identity rather than connection strings with keys.

## Recommendations
- [Official] Let MassTransit create topology from registered consumers (`ConfigureEndpoints(context)`); avoid manual bindings.
- [Official] Use an endpoint name formatter consistently (kebab case) across services.
- [Convention] One vhost (RabbitMQ) or namespace (Service Bus) per environment.
- [Convention] Keep consumers in Infrastructure; they call application services.
- [Official] Register the bus health check (MassTransit adds it with the `ready` tag) in readiness probes.

## Pitfalls
- [Official] Two applications sharing one vhost and endpoint names compete for each other's messages (seen while testing two providers in one broker).
- [Official] Messages published with no bound queue are dropped by RabbitMQ fanout exchanges; deploy consumers before publishers for new message types.
- [Convention] Hard-coding broker credentials in `appsettings.json`.

## Sources
- [MassTransit configuration](https://masstransit.io/documentation/configuration) — 8.5 — 2026-11-23
- [RabbitMQ transport](https://masstransit.io/documentation/transports/rabbitmq) — 2026-11-23
- [Azure Service Bus transport](https://masstransit.io/documentation/transports/azure-service-bus) — 2026-11-23
- [Topology / message naming](https://masstransit.io/documentation/configuration/topology) — 2026-11-23
- [RabbitMQ virtual hosts](https://www.rabbitmq.com/docs/vhosts) — 2026-11-23
