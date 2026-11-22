# Application services, auto API controllers, permissions

## Application service
<!-- external-snippet: https://abp.io/docs/latest/framework/architecture/domain-driven-design/application-services (not compiled in ReferenceApp) -->
```csharp
public interface IBookAppService : IApplicationService
{
    Task<BookDto> CreateAsync(CreateUpdateBookDto input);
}

[Authorize("BookStore.Books.Create")]
public class BookAppService : ApplicationService, IBookAppService
{
    private readonly IRepository<Book, Guid> _bookRepository;

    public BookAppService(IRepository<Book, Guid> bookRepository) => _bookRepository = bookRepository;

    public async Task<BookDto> CreateAsync(CreateUpdateBookDto input)
    {
        var book = new Book(GuidGenerator.Create(), input.Name, input.Price);
        await _bookRepository.InsertAsync(book);
        return ObjectMapper.Map<Book, BookDto>(book);
    }
}
```

## Auto API controllers
- Enabled with `PreConfigure<AbpAspNetCoreMvcOptions>(o => o.ConventionalControllers.Create(typeof(MyApplicationModule).Assembly))`.
- Route: `/api/app/<service-name-without-AppService>`; verb from the method prefix (`Get*`→GET, `Create*/Add*`→POST, `Update*`→PUT, `Delete*/Remove*`→DELETE, others→POST).
- Hide a service with `[RemoteService(IsEnabled = false)]`.

## Permissions
- Define in a `PermissionDefinitionProvider` (`context.AddGroup(...)`, `group.AddPermission(...)`), names as constants in `Application.Contracts`.
- Check declaratively `[Authorize(MyPermissions.Books.Create)]` or imperatively `await AuthorizationService.CheckAsync(...)`.

## Recommendations
- [Official] Accept and return DTOs; never expose entities from app services.
- [Official] Protect every app service method with a permission (class or method level).
- [Official] Use ABP's `GuidGenerator` for sequential GUIDs instead of `Guid.NewGuid()`.
- [Convention] Name methods with ABP's verb prefixes so generated routes are RESTful; override with `[HttpPost]` etc. when needed.
- [Convention] Object-level checks (ownership/tenant) still belong in the method (OWASP API1); ABP's multi-tenancy filter covers tenant isolation only.

## Pitfalls
- [Official] A method named `Process*` becomes `POST` with a verb-like route; review generated routes against rule `api.md`.
- [Official] Forgetting a permission on a new method leaves it authenticated-only (or anonymous if the service allows anonymous).

## Sources
- [Application services](https://abp.io/docs/latest/framework/architecture/domain-driven-design/application-services) — 10.7 — 2026-11-23
- [Auto API controllers](https://abp.io/docs/latest/framework/api-development/auto-controllers) — 10.7 — 2026-11-23
- [Authorization](https://abp.io/docs/latest/framework/fundamentals/authorization) — 10.7 — 2026-11-23
