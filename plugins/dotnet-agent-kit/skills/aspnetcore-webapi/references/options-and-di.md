# Options pattern and DI composition

## Options
Strongly typed settings, validated when the host starts:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Persistence/PersistenceExtensions.cs#options-validate-on-start -->
```csharp
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required]
    public DatabaseProvider Provider { get; set; } = DatabaseProvider.PostgreSql;

    [Required]
    public string ConnectionString { get; set; } = string.Empty;
}
```

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Persistence/PersistenceExtensions.cs#options-registration -->
```csharp
services.AddOptions<DatabaseOptions>()
    .Bind(configuration.GetSection(DatabaseOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
```

| Interface | Lifetime | Reloads | Use in |
|---|---|---|---|
| `IOptions<T>` | singleton | no | most services |
| `IOptionsSnapshot<T>` | scoped | per request | request-scoped services needing reload |
| `IOptionsMonitor<T>` | singleton | yes (`OnChange`) | singletons/background services needing reload |

## DI composition
- One `Add<Layer>()`/`Add<Feature>()` extension per area; `Program.cs` only composes (`AddApplication().AddInfrastructure(configuration)`).
- Lifetimes: `DbContext` and services using it are scoped; `IConnectionMultiplexer`, `HttpClient` factories, caches are singletons; background services resolve scoped dependencies via `IServiceScopeFactory`.

## Recommendations
- [Official] `ValidateDataAnnotations()` + `ValidateOnStart()` for every options type; `IValidateOptions<T>` for cross-property rules (return `ValidateOptionsResult.Fail`, do not throw).
- [Official] Keep secrets out of `appsettings.json`; bind them from user-secrets, environment variables or Key Vault.
- [Official] Development host validates scopes/build (`ValidateScopes`, `ValidateOnBuild`); keep it on.
- [Convention] Bind sections with a `SectionName` constant on the options class.
- [Convention] Prefer constructor injection; use keyed services (.NET 8+) only for genuinely multiple implementations.

## Pitfalls
- [Official] Reading `IConfiguration["Key"]` deep inside services spreads magic strings and skips validation.
- [Official] Injecting `IOptionsSnapshot<T>` into a singleton fails scope validation.
- [Official] Captive dependency: scoped service captured by a singleton lives forever and is shared across requests.
- [Convention] Validation inside the options class constructor runs on bind, not at startup, and produces poor messages.

## Sources
- [Options pattern in .NET](https://learn.microsoft.com/dotnet/core/extensions/options) — .NET 10 — 2026-11-23
- [Options validation (ValidateOnStart)](https://learn.microsoft.com/dotnet/core/extensions/options#options-validation) — 2026-11-23
- [Dependency injection guidelines](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection-guidelines) — .NET 10 — 2026-11-23
- [Service lifetimes and scope validation](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection#scope-validation) — 2026-11-23
- [Keyed services](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection#keyed-services) — 2026-11-23
- Port: SRC_AARON/skills/microsoft-extensions-configuration/** and SRC_AARON/skills/microsoft-extensions-dependency-injection/** (host-framework integration sections removed) (snapshot 2026-11-23)
