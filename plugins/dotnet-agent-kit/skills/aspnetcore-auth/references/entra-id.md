# Microsoft Entra ID (Microsoft.Identity.Web)

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Auth/AuthenticationSetup.cs#auth-entra-id -->
```csharp
// Microsoft Entra ID: issuer, audience and signing keys come from the tenant metadata.
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(entra);
```

Configuration (`appsettings.json`, non-secret values only):
```json
"AzureAd": { "Instance": "https://login.microsoftonline.com/", "TenantId": "<tenant-guid>", "ClientId": "<api-app-id>", "Audience": "api://referenceapp" }
```

## App registration
- **Expose an API**: Application ID URI (`api://...`) and delegated **scopes** (e.g. `Orders.Read`) for user-facing clients.
- **App roles**: `Orders.Read`, `Orders.Write` with allowed member types *Applications* (daemons) and/or *Users/Groups*.
- Callers get roles in the `roles` claim (app permissions or assigned users) and scopes in `scp` (delegated).
- Policy that accepts either, matching on the right claim:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Auth/AuthenticationSetup.cs#auth-scope-or-role -->
```csharp
internal static bool HasScopeOrRole(ClaimsPrincipal user, params string[] allowed)
{
    var scopes = user.FindAll(ScopeClaim).Concat(user.FindAll(ScopeClaimLong))
        .SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    var roles = user.FindAll("roles").Concat(user.FindAll(ClaimTypes.Role)).Select(c => c.Value);
    return scopes.Concat(roles).Any(v => allowed.Contains(v, StringComparer.Ordinal));
}
```

## Multi-tenant APIs
- Set `TenantId` to `organizations` or `common` and validate the issuer against an allow-list of tenant ids (custom issuer validator); never accept every tenant by default.
- Partition data by the `tid` claim and enforce it in resource-based checks.

## Recommendations
- [Official] Use Microsoft.Identity.Web for Entra-issued tokens; it handles issuer validation (including multi-tenant) and v1/v2 endpoints.
- [Official] Use app roles for application permissions; delegated scopes for user flows. Check `roles` vs `scp` accordingly.
- [Official] Use the `oid` claim (object id) as the stable user/service identity; `sub` is pairwise per application.
- [Convention] Keep role/scope names as constants shared by policies and tests.

## Pitfalls
- [Official] Accepting tokens from any tenant in a multi-tenant app without an issuer allow-list.
- [Official] Treating `scp` as a role claim (or vice versa) grants or denies the wrong callers.
- [Official] Client secrets in `appsettings.json`; use certificates, managed identity or Key Vault references.

## Sources
- [Protected web API: code configuration](https://learn.microsoft.com/entra/identity-platform/scenario-protected-web-api-app-configuration) — 2026-11-23
- [Verify scopes and app roles in a protected web API](https://learn.microsoft.com/entra/identity-platform/scenario-protected-web-api-verification-scope-app-roles) — 2026-11-23
- [Add app roles and get them from a token](https://learn.microsoft.com/entra/identity-platform/howto-add-app-roles-in-apps) — 2026-11-23
- [Access token claims reference (oid, sub, tid, roles, scp)](https://learn.microsoft.com/entra/identity-platform/access-token-claims-reference) — 2026-11-23
- [Microsoft.Identity.Web wiki](https://github.com/AzureAD/microsoft-identity-web/wiki) — 4.x — 2026-11-23
