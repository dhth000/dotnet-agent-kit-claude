# Repositories and unit of work

## Repositories
- Default generic repository per aggregate root/entity: `IRepository<TEntity, TKey>` — `GetAsync` (throws `EntityNotFoundException` → 404), `FindAsync` (null), `GetListAsync`, `InsertAsync`, `UpdateAsync`, `DeleteAsync`, `CountAsync`, `GetQueryableAsync`.
- Read-only access: inject `IReadOnlyRepository<TEntity, TKey>` (queries without change tracking).
- Custom repository: interface in Domain (`IPersonRepository : IRepository<Person, Guid>`), implementation deriving from `EfCoreRepository<TDbContext, Person, Guid>` in the EF Core project, using `GetDbContextAsync()`/`GetDbSetAsync()`.

<!-- external-snippet: https://abp.io/docs/latest/framework/architecture/domain-driven-design/repositories (not compiled in ReferenceApp) -->
```csharp
var queryable = await _personRepository.GetQueryableAsync();
var adults = await AsyncExecuter.ToListAsync(queryable.Where(p => p.Age >= 18).OrderBy(p => p.Name).Take(50));
```

## Unit of work
- App service methods, controller actions and repository methods run in a conventional UoW; repositories join the current one.
- Default transaction behaviour `Auto`: GET requests run without a DB transaction.
- Changes are saved when the UoW completes successfully; `CurrentUnitOfWork.SaveChangesAsync()` only for mid-method needs (e.g. database-generated keys). `InsertAsync(entity, autoSave: true)` saves immediately.
- `[UnitOfWork]` (attribute on `virtual` async methods) and `IUnitOfWorkManager.Begin(requiresNew: true, ...)` for custom scopes.

## Recommendations
- [Official] Use `GetQueryableAsync` + `AsyncExecuter` for LINQ with ABP's provider-agnostic async execution.
- [Official] Keep the core kit's EF guidance (projection, pagination, no N+1) — the generic repository does not change SQL behaviour.
- [Official] Avoid `autoSave: true` in loops; let the UoW commit once.

## Pitfalls
- [Official] Unintended persistence: tracked entities modified anywhere in the UoW are saved at the end.
- [Official] `[UnitOfWork]` on non-virtual methods of classes not created through ABP's interception has no effect.
- [Convention] `GetListAsync()` without a predicate on a large table loads everything.

## Sources
- [Repositories](https://abp.io/docs/latest/framework/architecture/domain-driven-design/repositories) — 10.7 — 2026-11-23
- [Unit of work](https://abp.io/docs/latest/framework/architecture/domain-driven-design/unit-of-work) — 10.7 — 2026-11-23
