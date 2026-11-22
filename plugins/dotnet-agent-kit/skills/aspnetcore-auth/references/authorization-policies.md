# Authorization policies

## Building blocks
- **Fallback policy**: applies to endpoints with no authorization metadata → require an authenticated user.
- **Named policies**: `AddAuthorizationBuilder().AddPolicy("orders:write", ...)`; endpoints use `RequireAuthorization("orders:write")`.
- **Requirements + handlers**: `IAuthorizationRequirement` with `AuthorizationHandler<TRequirement>` for reusable logic (registered in DI).
- **Resource-based**: `AuthorizationHandler<TRequirement, TResource>` invoked with `IAuthorizationService.AuthorizeAsync(user, resource, requirement)` after loading the resource.

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Auth/AuthenticationSetup.cs#auth-resource-based -->
```csharp
/// <summary>Resource-based authorization: the owner may cancel their own order; Orders.Write may cancel any.</summary>
internal sealed class OrderAuthorizationHandler : AuthorizationHandler<OperationAuthorizationRequirement, OrderResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, OperationAuthorizationRequirement requirement, OrderResource resource)
    {
        if (requirement.Name == OrderOperations.Cancel.Name)
        {
            var callerId = context.User.GetObjectId() ?? context.User.FindFirst("sub")?.Value;
            var isOwner = Guid.TryParse(callerId, out var id) && id == resource.OwnerId;
            if (isOwner || AuthenticationSetup.HasScopeOrRole(context.User, Permissions.OrdersWrite))
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}
```

## Recommendations
- [Official] Set a fallback policy requiring authenticated users; mark public endpoints with `AllowAnonymous()` explicitly.
- [Official] Use resource-based handlers for ownership/tenant checks; load only the data needed for the decision (ReferenceApp loads just the owner id).
- [Official] Handlers call `context.Succeed(requirement)`; they do not throw or write responses.
- [Convention] Keep authorization in the API layer; application services can assume an authorized caller but still enforce business rules.
- [Opinion] Express permission checks with `RequireAssertion` over claims (ReferenceApp). Alternative: Microsoft.Identity.Web `RequireScopeOrAppPermission` helpers when the API is Entra-only.

## Pitfalls
- [Official] Endpoint-level authorization only (`orders:read`) still lets user A read user B's order by id (BOLA).
- [Official] Function-level gaps: admin endpoints protected only by obscurity (OWASP API5).
- [Convention] `[AllowAnonymous]` overrides every other authorization attribute on the same endpoint.

## Sources
- [Policy-based authorization](https://learn.microsoft.com/aspnet/core/security/authorization/policies) — ASP.NET Core 10 — 2026-11-23
- [Resource-based authorization](https://learn.microsoft.com/aspnet/core/security/authorization/resourcebased) — 2026-11-23
- [Require authenticated users (fallback policy)](https://learn.microsoft.com/aspnet/core/security/authorization/secure-data#require-authenticated-users) — 2026-11-23
- [OWASP API1:2023 Broken Object Level Authorization](https://owasp.org/API-Security/editions/2023/en/0xa1-broken-object-level-authorization/) — 2026-11-23
- [OWASP API5:2023 Broken Function Level Authorization](https://owasp.org/API-Security/editions/2023/en/0xa5-broken-function-level-authorization/) — 2026-11-23
