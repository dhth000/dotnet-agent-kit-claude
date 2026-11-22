---
paths:
  - "**/Api/**/*.cs"
  - "**/*Controller*.cs"
  - "**/*Endpoints*.cs"
---
# RESTful API

Labels as in `csharp-style.md`.

## Resources and verbs
- [Convention] Resources are plural nouns (`/orders`, `/orders/{id}/lines`); no verbs in paths. Exception: a state-changing action that is not CRUD is a `POST` sub-resource (`POST /orders/{id}/cancel`).
- [Official] Use correct status codes: 201 + `Location` for create, 200/204 for success, 400 invalid input, 401 unauthenticated, 403 forbidden, 404 not found, 409 state conflict, 422 semantic rejection, 429 throttled.
- [Official] `GET` is safe and idempotent; `PUT`/`DELETE` are idempotent.
- [Convention] Collections are paginated (`page`/`pageSize` with a maximum, or a cursor) and return the paging metadata.

## Errors
- [Official] Every error body is RFC 9457 Problem Details (`AddProblemDetails`, `UseExceptionHandler`, `UseStatusCodePages`).
- [Team choice] Input validation failures return **400** with `ValidationProblemDetails` (`errors` dictionary). Reason: one status for all validation, matching ASP.NET Core defaults.
- [Official] Never return stack traces, exception messages of unexpected errors, SQL or internal identifiers to clients.
- [Convention] Map known exceptions centrally (`IExceptionHandler`), not with try/catch in each endpoint.

## Contract
- [Official] Version the API with `Asp.Versioning` (URL segment `/api/v{version}` or header); never break a published version.
- [Official] Every endpoint is described in OpenAPI (name, tags, typed results / `Produces*`).
- [Convention] Request and response bodies are DTO records; never bind to or return EF entities (over-posting).
- [Convention] `POST` that creates a resource with side effects (payment, order) requires an `Idempotency-Key` header: store key + request hash + response, replay on retry, 409 while in progress, 422 if the key is reused with a different body.

## Operability
- [Official] Expose liveness and readiness health checks; readiness covers critical dependencies.
- [Official] Apply rate limiting to public endpoints and return 429.
- [Official] Use `IHttpClientFactory`/typed clients with timeouts and a resilience handler for outbound HTTP.

Details: skill `aspnetcore-webapi` (auth: `aspnetcore-auth`).

## Sources
- [RFC 9457 Problem Details for HTTP APIs](https://www.rfc-editor.org/rfc/rfc9457) — 2026-11-23
- [Handle errors in ASP.NET Core APIs](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling-api) — ASP.NET Core 10 — 2026-11-23
- [Minimal API validation](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/validation) — ASP.NET Core 10 — 2026-11-23
- [RFC 9110 HTTP Semantics (methods, status codes)](https://www.rfc-editor.org/rfc/rfc9110) — 2026-11-23
- [ASP.NET API Versioning wiki](https://github.com/dotnet/aspnet-api-versioning/wiki) — 10.x — 2026-11-23
- [Generate OpenAPI documents](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/aspnetcore-openapi) — ASP.NET Core 10 — 2026-11-23
- [Rate limiting middleware](https://learn.microsoft.com/aspnet/core/performance/rate-limit) — ASP.NET Core 10 — 2026-11-23
- [Health checks](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks) — ASP.NET Core 10 — 2026-11-23
- [IETF draft: The Idempotency-Key HTTP Header Field](https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/) — 2026-11-23
- [Microsoft REST API Guidelines](https://github.com/microsoft/api-guidelines/blob/vNext/azure/Guidelines.md) — 2026-11-23
