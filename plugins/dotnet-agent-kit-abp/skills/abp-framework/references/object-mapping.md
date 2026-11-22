# Object mapping

## Status (verified 2026-11-23)
- ABP 10+ templates and modules use **Mapperly** (`Volo.Abp.Mapperly`, module `AbpMapperlyModule`): compile-time source generation, no reflection.
- `Volo.Abp.AutoMapper` uses AutoMapper 14.x, which the ABP docs flag as having known DoS vulnerabilities with no patch; AutoMapper 15+ is commercial (Lucky Penny), usable through `Volo.Abp.LuckyPenny.AutoMapper` with a license. Do not combine the two AutoMapper integrations.

## Mapperly mapper
<!-- external-snippet: https://abp.io/docs/latest/framework/infrastructure/object-to-object-mapping (not compiled in ReferenceApp) -->
```csharp
[Mapper]
public partial class BookToBookDtoMapper : MapperBase<Book, BookDto>
{
    public override partial BookDto Map(Book source);
}
```
Usage stays `ObjectMapper.Map<Book, BookDto>(book)`; two-way mappings derive from `TwoWayMapperBase<TSource, TDestination>`.

## Recommendations
- [Official] New mappings use Mapperly; add `AbpMapperlyModule` to `[DependsOn]`.
- [Official] Migrating from AutoMapper: replace packages/modules, convert each `Profile`/`CreateMap` to a Mapperly mapper class (ABP migration guide).
- [Convention] Keep mappers next to the application layer that owns the DTOs.

## Pitfalls
- [Official] Keeping `Volo.Abp.AutoMapper` (AutoMapper 14.x) in production without assessing the published vulnerability.
- [Convention] Mapperly silently ignoring unmapped properties unless diagnostics are configured; review generated warnings.

## Sources
- [Object to object mapping](https://abp.io/docs/latest/framework/infrastructure/object-to-object-mapping) — 10.7 — 2026-11-23
- [Migration guide: AutoMapper to Mapperly](https://abp.io/docs/latest/release-info/migration-guides/AutoMapper-To-Mapperly) — 2026-11-23
- [LuckyPenny AutoMapper integration](https://abp.io/docs/latest/framework/infrastructure/luckypenny-automapper) — 2026-11-23
- [Mapperly documentation](https://mapperly.riok.app/docs/intro/) — 2026-11-23
