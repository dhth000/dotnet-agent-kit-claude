# Correlation and observability

The ReferenceApp has no tracing exporter configured; this reference gives the minimal setup to add, with official docs. No compiled snippet.

## Correlation
- MassTransit headers carry `MessageId`, `ConversationId` (whole flow), `CorrelationId` (business correlation, e.g. saga id), `InitiatorId` (causing message).
- Use the business id (`OrderId`) as `CorrelationId` for sagas; log it in every consumer (`LoggerMessage` with `{OrderId}`).
- MassTransit propagates W3C trace context (`traceparent`) in message headers, so HTTP → outbox → consumer forms one distributed trace once tracing is enabled.

## Minimal OpenTelemetry
- Packages: `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Instrumentation.AspNetCore`, an exporter (OTLP).
- `services.AddOpenTelemetry().WithTracing(t => t.AddAspNetCoreInstrumentation().AddSource("MassTransit").AddOtlpExporter())` and `.WithMetrics(m => m.AddMeter("MassTransit"))`.
- EF Core: add the `Microsoft.EntityFrameworkCore` activity source/instrumentation if SQL spans are needed (watch cardinality and PII in statements).

## What to monitor
| Signal | Why |
|---|---|
| `_error` queue depth | faulted messages need action |
| consumer duration / fault rate | slow or failing consumers |
| outbox backlog (`OutboxMessage` row count/age) | delivery service stuck or broker down |
| saga instances stuck in a state | missing events / timeouts |

## Recommendations
- [Official] Enable the `MassTransit` ActivitySource and Meter when adding OpenTelemetry.
- [Convention] Include business ids, not payloads, in logs and span attributes (PII).
- [Convention] Alert on `_error` queue growth and outbox age.

## Pitfalls
- [Convention] Logging whole message bodies leaks personal data and secrets.
- [Convention] Starting a new trace in each consumer (ignoring propagated context) breaks end-to-end traces.

## Sources
- [MassTransit observability (OpenTelemetry)](https://masstransit.io/documentation/configuration/observability) — 8.5 — 2026-11-23
- [MassTransit message headers](https://masstransit.io/documentation/concepts/messages#message-headers) — 2026-11-23
- [.NET observability with OpenTelemetry](https://learn.microsoft.com/dotnet/core/diagnostics/observability-with-otel) — 2026-11-23
- [W3C Trace Context](https://www.w3.org/TR/trace-context/) — 2026-11-23
