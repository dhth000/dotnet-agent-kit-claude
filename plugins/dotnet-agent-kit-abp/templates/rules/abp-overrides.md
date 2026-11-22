---
paths:
  - "**/*.cs"
---
# ABP overrides (installed only with --with-abp)

Applies to code inside ABP modules (projects referencing `Volo.Abp.*`). Everything not listed here follows the core rules. Labels as in `csharp-style.md`.

## Overridden core rules
- [Official] Use ABP generic repositories (`IRepository<TEntity, TKey>`) and custom repositories deriving from `EfCoreRepository<...>`; the core "no generic repository" rule does not apply in ABP modules.
- [Official] Let ABP's conventional unit of work save changes; call `CurrentUnitOfWork.SaveChangesAsync()` only when values are needed mid-method.
- [Official] Application services exposed through auto API controllers are allowed; review generated verbs/routes against `api.md`.
- [Official] ABP endpoints may return ABP's `RemoteServiceErrorResponse` instead of RFC 9457 ProblemDetails.
- [Team choice] Publish integration events with ABP's distributed event bus + outbox/inbox; MassTransit only for capabilities ABP lacks. Reason: one messaging stack per service.
- [Official] Use Mapperly (`Volo.Abp.Mapperly`) for object mapping; AutoMapper needs a license decision.

## Never relaxed
- [Official] Everything in `security.md` (secrets, input validation, authorization incl. object-level checks, TLS, CORS, password hashing).
- [Official] No `UserFriendlyException(ex.Message)` wrapping of unexpected exceptions; throw `UserFriendlyException`/`BusinessException` only for intentional business messages and let ABP handle the rest.
- [Official] `SendExceptionsDetailsToClients` stays false outside development.
- [Official] Async rules (`csharp-style.md`): no `.Result`/`.Wait()`, pass cancellation where APIs accept it.
- [Official] No personal data or secrets in logs or audit logs beyond documented needs.
- [Official] Migration safety rules in `efcore.md`.

Details: skill `abp-framework`.

## Sources
- [ABP exception handling](https://abp.io/docs/latest/framework/fundamentals/exception-handling) — 10.7 — 2026-11-23
- [ABP repositories](https://abp.io/docs/latest/framework/architecture/domain-driven-design/repositories) — 2026-11-23
- [ABP unit of work](https://abp.io/docs/latest/framework/architecture/domain-driven-design/unit-of-work) — 2026-11-23
- [ABP auto API controllers](https://abp.io/docs/latest/framework/api-development/auto-controllers) — 2026-11-23
- [ABP distributed event bus](https://abp.io/docs/latest/framework/infrastructure/event-bus/distributed) — 2026-11-23
- [ABP object mapping](https://abp.io/docs/latest/framework/infrastructure/object-to-object-mapping) — 2026-11-23
