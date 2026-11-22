# Endpoints, DTOs and OpenAPI

## DTOs
| Role | Name | Shape |
|---|---|---|
| Create input | `Place<Resource>Request` / `Create<Resource>Request` | `sealed record` with `init` properties + DataAnnotations |
| Output | `<Resource>Dto` / `<Resource>Response` | positional `sealed record` |
| Collection | `PagedResult<T>` | items + page + pageSize + total |

DTOs never contain EF entities; enums serialize as strings; instants are `DateTimeOffset`.

## Pipeline order (ReferenceApp `Program.cs`)

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Program.cs#api-pipeline -->
```csharp
app.UseExceptionHandler(); // unhandled exceptions -> ProblemDetails 500, never a stack trace
app.UseStatusCodePages();   // empty 4xx/5xx bodies (401, 404, 429) -> ProblemDetails
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Configuration.GetValue<bool>("OpenApi:Enabled"))
{
    app.MapOpenApi().WithDocumentPerVersion().AllowAnonymous();
}

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();
app.MapOrdersEndpoints();
```

## OpenAPI with versioning

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Program.cs#api-versioning-openapi-setup -->
```csharp
builder.Services
    .AddApiVersioning(o =>
    {
        o.DefaultApiVersion = new ApiVersion(1, 0);
        o.ReportApiVersions = true;
        o.ApiVersionReader = new UrlSegmentApiVersionReader();
    })
    .AddApiExplorer(o =>
    {
        o.GroupNameFormat = "'v'VVV";
        o.SubstituteApiVersionInUrl = true;
    })
    .AddOpenApi(); // one OpenAPI document per API version
```

## Recommendations
- [Official] Every endpoint has `WithName`, `WithTags` and declares error responses (`ProducesProblem`) not inferable from typed results.
- [Official] XML `<summary>` comments on DTOs flow into the OpenAPI document (.NET 10 source generator).
- [Official] Accept `CancellationToken` in handlers and forward it.
- [Official] Use `MapGroup` to share route prefix, version set, tags, authorization and rate-limit policy.
- [Convention] Keep a `.http` file with one request per endpoint for manual checks; it is documentation, not a test.
- [Team choice] Commands that are not CRUD are `POST /resources/{id}/<action>` (e.g. `/cancel`). Reason: explicit, idempotency-friendly, no verb overloading of PATCH.

## Pitfalls
- [Official] Binding route/query values to complex types without `[AsParameters]` silently reads them from the body.
- [Convention] Returning `200` from a create endpoint; clients cannot discover the new resource without `Location`.
- [Convention] Mixing controllers and Minimal APIs in one service doubles conventions for filters and errors.

## Sources
- [Minimal APIs overview](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/overview) — ASP.NET Core 10 — 2026-11-23
- [Create responses in Minimal API apps (TypedResults)](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/responses) — 2026-11-23
- [Route groups (MapGroup)](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/route-handlers#route-groups) — 2026-11-23
- [Generate OpenAPI documents](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/aspnetcore-openapi) — ASP.NET Core 10 — 2026-11-23
- [OpenAPI XML documentation comment support](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/openapi-comments) — 2026-11-23
- [Use .http files](https://learn.microsoft.com/aspnet/core/test/http-files) — 2026-11-23
- Port: SRC_MS/plugins/dotnet-aspnetcore/skills/dotnet-webapi/SKILL.md (steps 2–4, 7–8; RFC 7807 reference updated to RFC 9457) (snapshot 2026-11-23)
