# Modules and layers

Every ABP package/project is a module: a class deriving from `AbpModule`, declaring dependencies with `[DependsOn]` and registering services in `ConfigureServices`.

<!-- external-snippet: https://abp.io/docs/latest/framework/architecture/modularity/basics (not compiled in ReferenceApp) -->
```csharp
[DependsOn(typeof(AbpAspNetCoreMvcModule))]
public class BlogModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // context.Services.Add...
    }
}
```

## Layered solution (typical template)
| Project | Contains |
|---|---|
| `*.Domain.Shared` | constants, enums, error codes, localization resources |
| `*.Domain` | entities/aggregates, domain services, repository interfaces |
| `*.Application.Contracts` | DTOs, app service interfaces, permission definitions |
| `*.Application` | app service implementations, mappers |
| `*.EntityFrameworkCore` | DbContext, EF configuration, custom repositories, migrations |
| `*.HttpApi` / host | controllers (if any), host configuration |
Project names vary with template options; verify in the actual solution before assuming.

## Recommendations
- [Official] Add new functionality to the layer that matches its responsibility; respect the template's dependency direction (it mirrors the core kit's Clean Architecture rules).
- [Official] Configure options in `ConfigureServices` of the module that owns them (`Configure<TOptions>(...)`).
- [Convention] Keep cross-module communication through contracts (app service interfaces, events), not through other modules' domain internals.

## Pitfalls
- [Official] A missing `[DependsOn]` means the dependency's services and options are not configured, producing runtime resolution errors.
- [Convention] Assuming template project names from documentation; they depend on the selected options.

## Sources
- [ABP modularity basics](https://abp.io/docs/latest/framework/architecture/modularity/basics) — 10.7 docs — 2026-11-23
- [ABP layered web application](https://abp.io/docs/latest/get-started/layered-web-application) — 10.7 docs — 2026-11-23
- [ABP solution templates](https://abp.io/docs/latest/solution-templates) — 2026-11-23
