---
name: abp-framework
description: "Work inside ABP Framework (Volo.Abp.*) solutions: modules and layers, application services with auto API controllers and permissions, ABP repositories and unit of work, object mapping with Mapperly (AutoMapper licensing), ABP distributed event bus vs MassTransit, exception handling (BusinessException, UserFriendlyException) and which core kit rules ABP overrides. Activate ONLY when the repository references Volo.Abp.* packages. USE FOR: adding an ABP application service/entity/permission, ABP repository and UoW behaviour, ABP object mapping, ABP event bus outbox, ABP error handling. DO NOT USE FOR: non-ABP ASP.NET Core APIs (use aspnetcore-webapi), plain EF Core questions (use efcore), MassTransit sagas (use masstransit)."
license: MIT
user-invocable: false
metadata:
  status: experimental
  sources: "New content based on abp.io/docs/latest (10.7 docs; Volo.Abp.* 11.0.0 on NuGet, 2026-11-23). Snippets are NOT compiled in the ReferenceApp."
---
# ABP Framework (optional add-on)

Use only when `Volo.Abp.*` packages are referenced (check `Directory.Packages.props` / `*.csproj`). ABP-specific overrides of the core rules are in rule `abp-overrides.md` (installed with `--with-abp`). Code blocks here come from abp.io documentation and are **not compiled in the ReferenceApp**.

## When to use
- Adding an application service, entity, repository, permission or DTO mapping in an ABP solution.
- Unexpected ABP behaviour: auto-saved changes, generated HTTP routes, 403 on business errors, hidden exception messages.
- Choosing between ABP's distributed event bus and MassTransit.

## Workflow: add a feature in an ABP layered solution
1. Domain: entity/aggregate root (`AggregateRoot<Guid>`), domain service if needed; constants and error codes in `*.Domain.Shared`.
2. Contracts: DTOs and `I<Name>AppService : IApplicationService` in `*.Application.Contracts`; permission names + `PermissionDefinitionProvider`.
3. Application: `<Name>AppService : ApplicationService`, inject `IRepository<TEntity, Guid>`, `[Authorize(<permission>)]`, Mapperly mapper.
4. EF Core: `DbSet` + configuration in the `*.EntityFrameworkCore` project; migration with `dotnet ef`.
5. HTTP: auto API controllers expose the app service (`/api/app/<name>`); verify routes and verbs.
6. Tests: follow the solution's ABP test base classes (`*.Application.Tests`, `*.EntityFrameworkCore.Tests`).

## Recommendations
- [Official] Use ABP's generic repositories (`IRepository<TEntity, TKey>`) for aggregates; custom repository interfaces only for complex queries.
- [Official] Rely on ABP's conventional unit of work for app service methods; call `CurrentUnitOfWork.SaveChangesAsync()` only when you need generated values before the method ends.
- [Official] Use Mapperly (`Volo.Abp.Mapperly`) for new mappings; AutoMapper 14.x has known DoS vulnerabilities without patches, newer AutoMapper needs a commercial license.
- [Official] Use `BusinessException` with namespaced error codes (`MyApp:00042`) + localization for business errors; map status codes with `AbpExceptionHttpStatusCodeOptions`.
- [Official] Keep `SendExceptionsDetailsToClients = false` outside development.
- [Team choice] Within an ABP solution, use ABP's distributed event bus with its outbox/inbox; introduce MassTransit only for sagas/advanced routing that ABP does not provide. Reason: one messaging stack per service.

## Pitfalls
- [Official] Wrapping every app service method in `try/catch` and throwing `new UserFriendlyException(ex.Message)` sends internal details (SQL, stack-related text) to clients. Let ABP's exception handling handle unexpected exceptions; throw `UserFriendlyException`/`BusinessException` only for intentional business messages.
- [Official] Business exceptions default to HTTP 403 in ABP; map them (e.g. to 409) if the API contract requires.
- [Official] Changes are saved automatically at the end of the unit of work — code that "only reads" an entity and modifies it by accident persists the change.
- [Official] Methods using `[UnitOfWork]` on non-app-service classes must be `virtual`.
- [Convention] Mixing core-kit patterns (no generic repository, explicit `SaveChangesAsync`) into ABP modules creates two conventions in one codebase; follow ABP inside ABP modules.

## References
| Topic | File |
|---|---|
| Modules, layers, solution structure | [references/modules-and-layers.md](references/modules-and-layers.md) |
| Application services, auto API controllers, permissions | [references/application-services.md](references/application-services.md) |
| Repositories and unit of work | [references/repositories-and-uow.md](references/repositories-and-uow.md) |
| Object mapping (Mapperly, AutoMapper license) | [references/object-mapping.md](references/object-mapping.md) |
| Distributed event bus vs MassTransit | [references/distributed-events-vs-masstransit.md](references/distributed-events-vs-masstransit.md) |
| What ABP changes relative to the core kit rules | [references/abp-vs-kit-rules.md](references/abp-vs-kit-rules.md) |

## Evidence
Sources at the end of each reference. A/B evaluation: `NOT RUN` for this optional skill (see `docs/eval-results.md#abp-framework`); status `experimental`.

## Project overlay
If `.dotnet-agent-kit/overlays/abp-framework.md` exists in the target repository, read it and apply it on top of this skill. Overlays never relax rule `security.md`.
