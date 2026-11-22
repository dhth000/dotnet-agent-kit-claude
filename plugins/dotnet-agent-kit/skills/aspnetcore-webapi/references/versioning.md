# API versioning and compatibility

## Setup (Asp.Versioning 10.x)
- `AddApiVersioning(...)` with `DefaultApiVersion`, `ReportApiVersions = true`, and a reader (`UrlSegmentApiVersionReader` for `/api/v{version:apiVersion}/...`).
- `.AddApiExplorer(o => { o.GroupNameFormat = "'v'VVV"; o.SubstituteApiVersionInUrl = true; })` + `.AddOpenApi()` (package `Asp.Versioning.OpenApi`).
- Minimal APIs: `app.NewApiVersionSet().HasApiVersion(new ApiVersion(1, 0)).Build()` applied with `.WithApiVersionSet(...)` on the group (see SKILL.md example).

## What breaks clients (needs a new version)
- Removing/renaming a field, route, or query parameter; changing a field type or format.
- Making an optional input required; tightening validation of existing fields.
- Changing status codes or error `type`s that clients branch on.
- Changing default sort/paging semantics.

## Safe within a version
- Adding optional request fields, response fields, endpoints, enum values *if clients ignore unknown values* (document it).

## Recommendations
- [Official] Choose one version reader per API (URL segment, header or query) and document it.
- [Official] Mark old versions deprecated (`HasDeprecatedApiVersion`) and report supported/deprecated versions in headers before removing them.
- [Convention] Extend-only: evolve by adding; remove only in a new major version after a deprecation window.
- [Convention] Keep one OpenAPI document per version and diff it in PRs to catch accidental breaks.

## Pitfalls
- [Convention] Silent behaviour changes (same contract, different semantics) are breaking changes too.
- [Official] Forgetting `SubstituteApiVersionInUrl` leaves `{version}` placeholders in OpenAPI paths.

## Sources
- [ASP.NET API Versioning wiki](https://github.com/dotnet/aspnet-api-versioning/wiki) — 10.x — 2026-11-23
- [ASP.NET API Versioning: Minimal APIs](https://github.com/dotnet/aspnet-api-versioning/wiki/Minimal-APIs) — 2026-11-23
- [Microsoft REST API Guidelines: versioning](https://github.com/microsoft/api-guidelines/blob/vNext/azure/Guidelines.md#api-versioning) — 2026-11-23
- [Breaking change rules (.NET)](https://learn.microsoft.com/dotnet/standard/library-guidance/breaking-changes) — 2026-11-23
- Port: SRC_AARON/skills/csharp-api-design/SKILL.md (extend-only design, safe/unsafe change lists) (snapshot 2026-11-23)
