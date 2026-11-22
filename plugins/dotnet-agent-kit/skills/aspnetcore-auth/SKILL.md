---
name: aspnetcore-auth
description: "Secure ASP.NET Core APIs with JWT bearer, OAuth2 and Microsoft Entra ID: token validation, Microsoft.Identity.Web, app roles vs delegated scopes, authorization policies, fallback policy, resource-based (object-level) authorization, service-to-service client credentials, and testing auth with WebApplicationFactory. USE FOR: protecting endpoints, 401 vs 403 issues, configuring AddJwtBearer or AddMicrosoftIdentityWebApi, roles/scopes policies, 'user can only access their own order' checks, calling another API with client credentials, faking auth in integration tests. DO NOT USE FOR: generic endpoint design or ProblemDetails (use aspnetcore-webapi), secrets handling in config (rule security.md), reviewing a whole diff for security (use code-review)."
license: MIT
user-invocable: false
metadata:
  status: stable
  sources: "New content (no port)."
---
# ASP.NET Core authentication and authorization

Always-on constraints: rule `security.md`. Examples: `src/ReferenceApp.Api/Auth/AuthenticationSetup.cs`.

## When to use
- Adding/changing authentication (JWT bearer, Entra ID) or authorization policies.
- Endpoints return 401/403 unexpectedly, or a user can read/change another user's data.
- A service must call another API with its own identity (client credentials).
- Integration tests need authenticated callers.

## Workflow: protect an endpoint
1. Confirm the fallback policy requires authentication (everything is protected unless `AllowAnonymous`).
2. Pick the permission: **app role** (`roles` claim; daemon/app permissions or user roles) or **delegated scope** (`scp` claim; user signed in to a client app).
3. Add/reuse a named policy that accepts the right roles/scopes; attach with `RequireAuthorization(policy)`.
4. If access depends on *which* resource (owner, tenant), add a resource-based check in the handler with `IAuthorizationService`.
5. Test 401 (no token), 403 (wrong permission / not owner) and the allowed path.

Fallback + named policies:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Auth/AuthenticationSetup.cs#auth-policies -->
```csharp
services.AddAuthorizationBuilder()
    // Every endpoint requires an authenticated caller unless it opts out with AllowAnonymous().
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(Policies.OrdersRead, p => p.RequireAssertion(ctx =>
        HasScopeOrRole(ctx.User, Permissions.OrdersRead, Permissions.OrdersWrite)))
    .AddPolicy(Policies.OrdersWrite, p => p.RequireAssertion(ctx =>
        HasScopeOrRole(ctx.User, Permissions.OrdersWrite)));
services.AddSingleton<IAuthorizationHandler, OrderAuthorizationHandler>();
```

Object-level check in the endpoint (OWASP API1 BOLA):

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Endpoints/OrdersEndpoints.cs#api-resource-authz-endpoint -->
```csharp
internal static async Task<Results<Ok<OrderDto>, NotFound, ForbidHttpResult>> CancelOrderAsync(
    Guid id,
    ClaimsPrincipal user,
    OrderService orders,
    IAuthorizationService authorization,
    CancellationToken cancellationToken)
{
    var owner = await orders.GetOrderOwnerAsync(id, cancellationToken);
    if (owner is null)
    {
        return TypedResults.NotFound();
    }

    var decision = await authorization.AuthorizeAsync(user, new OrderResource(owner.Value), OrderOperations.Cancel);
    if (!decision.Succeeded)
    {
        return TypedResults.Forbid();
    }

    return TypedResults.Ok(await orders.CancelOrderAsync(id, cancellationToken));
}
```

## Decision tree: which authentication setup?
- Tokens issued by Microsoft Entra ID → `AddMicrosoftIdentityWebApi(configuration.GetSection("AzureAd"))` (validates issuer/audience/keys from tenant metadata; supports multi-tenant issuer validation).
- Tokens from another OIDC provider → `AddJwtBearer` with `Authority` + `Audience`, `MapInboundClaims = false`, explicit `TokenValidationParameters`.
- Calls between your own services → client credentials (app roles on the called API; token acquisition + caching on the caller).
- Browser sign-in (cookies/OIDC) → out of scope for this kit (API-only services).

## Recommendations
- [Official] Validate issuer, audience, lifetime and signing key; keep `ClockSkew` small (default 5 min; ReferenceApp uses 1 min).
- [Official] Set `MapInboundClaims = false` (or rely on Microsoft.Identity.Web defaults) so `sub`, `roles`, `scp` keep their JWT names.
- [Official] Use app roles for application permissions and scopes for delegated permissions; check the right claim for each.
- [Official] Use resource-based authorization for ownership/tenancy rules, not only role checks.
- [Convention] Policies are named by permission (`orders:write`), not by role, so roles can change without touching endpoints.
- [Convention] Return 404 instead of 403 when the existence of a resource itself is sensitive.

## Pitfalls
- [Official] `ValidateIssuer = false` / `ValidateAudience = false` accepts tokens minted for other applications or tenants.
- [Official] `RequireHttpsMetadata = false` outside local development allows metadata tampering.
- [Official] Checking `User.IsInRole` when the role claim type is not configured (`RoleClaimType`) always returns false or reads the wrong claim.
- [Official] Endpoint-level role checks without object-level checks → broken object level authorization (OWASP API1).
- [Convention] `[AllowAnonymous]` copied onto a whole controller/group to make one action public.

## References
| Topic | File |
|---|---|
| JWT bearer validation and pitfalls | [references/jwt-bearer.md](references/jwt-bearer.md) |
| Microsoft Entra ID with Microsoft.Identity.Web | [references/entra-id.md](references/entra-id.md) |
| Service-to-service OAuth2 client credentials | [references/oauth2-service-to-service.md](references/oauth2-service-to-service.md) |
| Policies, requirements, resource-based, fallback | [references/authorization-policies.md](references/authorization-policies.md) |
| Testing auth with WebApplicationFactory | [references/testing-auth.md](references/testing-auth.md) |

## Evidence
Sources at the end of each reference. A/B results: `docs/eval-results.md#aspnetcore-auth`.

## Project overlay
If `.dotnet-agent-kit/overlays/aspnetcore-auth.md` exists in the target repository, read it and apply it on top of this skill (e.g. tenant ids, role names). Overlays never relax rule `security.md`.
