# Testing authentication and authorization

Replace the token validator, not the authorization rules: a test authentication handler builds a `ClaimsPrincipal` from request headers, while real policies and resource handlers run unchanged.

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Infrastructure/TestDoubles.cs#test-auth-handler -->
```csharp
/// <summary>
/// Authenticates from test headers instead of a real token. Missing header => anonymous (401 path is testable).
/// Claim names match what Entra ID issues: "oid", "roles".
/// </summary>
public sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";
    public const string UserHeader = "X-Test-User";
    public const string RolesHeader = "X-Test-Roles";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var user = Request.Headers[UserHeader].ToString();
        if (string.IsNullOrEmpty(user))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim> { new("oid", user), new("sub", user), new("name", "test-user") };
        claims.AddRange(Request.Headers[RolesHeader].ToString()
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(role => new Claim("roles", role)));

        var identity = new ClaimsIdentity(claims, SchemeName, nameType: "name", roleType: "roles");
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
```

Registered in the factory's `ConfigureTestServices` with `services.AddAuthentication(TestAuthHandler.SchemeName).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(...)` (skill `integration-testing`).

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Api/OrdersApiTests.cs#test-resource-authz-403 -->
```csharp
[Theory]
[MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
public async Task CancelOrder_ByAnotherUserWithoutRole_Returns403(DatabaseProvider provider)
{
    var app = await StartAsync(provider);
    using var writer = Writer(app);
    var order = await ReadAsync<OrderDto>(await PostOrderAsync(writer, ValidRequest(Guid.NewGuid())));
    using var stranger = app.CreateClientFor(Guid.NewGuid());

    var response = await stranger.PostAsync($"/api/v1/orders/{order.Id}/cancel", null, Ct);

    response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
}
```

## Minimum test matrix per protected endpoint
| Case | Expect |
|---|---|
| No credentials | 401 |
| Authenticated, missing role/scope | 403 |
| Authenticated, has permission, not owner (resource-based) | 403 (or 404 by design) |
| Allowed caller | 2xx |

## Recommendations
- [Official] Use the same claim names as production tokens (`oid`, `roles`, `scp`) in test principals.
- [Convention] Keep a helper that creates a client for a given user id and roles.
- [Convention] Add at least one test that uses a real signed JWT if token validation parameters are customized.

## Pitfalls
- [Convention] Disabling authorization in tests (`AllowAnonymous` filters, `AuthorizeFilter` removal) hides missing policies.
- [Convention] A test handler that always succeeds makes 401 paths untestable; return `NoResult()` when no header is sent.

## Sources
- [Integration tests: mock authentication](https://learn.microsoft.com/aspnet/core/test/integration-tests#mock-authentication) — ASP.NET Core 10 — 2026-11-23
- [AuthenticationHandler<TOptions>](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authentication.authenticationhandler-1) — 2026-11-23
- [Access token claims reference](https://learn.microsoft.com/entra/identity-platform/access-token-claims-reference) — 2026-11-23
