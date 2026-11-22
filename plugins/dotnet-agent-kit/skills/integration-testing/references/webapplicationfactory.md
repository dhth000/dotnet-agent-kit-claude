# WebApplicationFactory

## Pattern
- `WebApplicationFactory<Program>` (Program declared `public partial class Program;`).
- Configuration through `builder.UseSetting(key, value)` — visible while `Program.cs` builds services.
- `ConfigureTestServices` runs after the app's registrations: replace boundaries with `RemoveAll<T>()` + `AddSingleton<T>(fake)`.
- One factory per configuration (here: per database provider), reused across tests; dispose at the end.

Theory over providers, asserting HTTP and database state:

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Api/OrdersApiTests.cs#test-api-theory-per-provider -->
```csharp
[Theory]
[MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
public async Task PlaceOrder_ValidRequest_Returns201WithLocationAndPersistsOrder(DatabaseProvider provider)
{
    var app = await StartAsync(provider);
    using var client = Writer(app);

    var response = await PostOrderAsync(client, ValidRequest());

    response.StatusCode.ShouldBe(HttpStatusCode.Created);
    var order = await ReadAsync<OrderDto>(response);
    response.Headers.Location!.ToString().ShouldBe($"/api/v1/orders/{order.Id}");
    order.TotalAmount.ShouldBe(25.5m);
    (await WithDbAsync(app, db => db.Orders.CountAsync(Ct))).ShouldBe(1);
}
```

## Recommendations
- [Official] Replace only external boundaries (identity provider, clock, third-party HTTP); keep middleware, filters, validation and authorization real.
- [Official] Use `UseEnvironment("Testing")` and keep test-only configuration out of `appsettings.json`.
- [Convention] Provide helpers to create authenticated clients for a user/role combination.
- [Convention] Verify state through a fresh DI scope (`Services.CreateAsyncScope()`), not through the request's context.

## Pitfalls
- [Official] Configuration added with `ConfigureAppConfiguration` may be read too late by minimal-hosting `Program.cs` code that reads configuration eagerly; `UseSetting` avoids it.
- [Official] `ValidateOnStart` options fail host startup in tests if required settings are missing; supply them explicitly.
- [Convention] Creating a new factory per test multiplies startup time (bus, caches, health checks).

## Sources
- [Integration tests in ASP.NET Core](https://learn.microsoft.com/aspnet/core/test/integration-tests) — ASP.NET Core 10 — 2026-11-23
- [Customize WebApplicationFactory (ConfigureTestServices)](https://learn.microsoft.com/aspnet/core/test/integration-tests#customize-webapplicationfactory) — 2026-11-23
- [Minimal API testing: configuration in WebApplicationFactory](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/test-min-api) — 2026-11-23
