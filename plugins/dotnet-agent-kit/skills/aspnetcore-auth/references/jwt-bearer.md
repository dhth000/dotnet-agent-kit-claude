# JWT bearer authentication

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/Auth/AuthenticationSetup.cs#auth-jwt-bearer -->
```csharp
var jwt = configuration.GetSection("Jwt");
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.Authority = jwt["Authority"];      // HTTPS metadata endpoint (RequireHttpsMetadata stays true)
        o.Audience = jwt["Audience"];
        o.MapInboundClaims = false;          // keep "sub", "roles", "scp" as issued
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromMinutes(1), // default is 5 minutes
            NameClaimType = "name",
            RoleClaimType = "roles",
        };
    });
```

## Checklist
| Setting | Value | Why |
|---|---|---|
| `Authority` | HTTPS issuer URL | keys and issuer from OIDC metadata |
| `Audience` | this API's identifier | rejects tokens for other APIs |
| `ValidateIssuer/Audience/Lifetime/IssuerSigningKey` | `true` | defaults; never disable |
| `RequireHttpsMetadata` | `true` (default) | metadata over TLS only |
| `MapInboundClaims` | `false` | keep `sub`, `roles`, `scp` names |
| `RoleClaimType` / `NameClaimType` | `roles` / `name` (or `sub`) | `IsInRole` and `User.Identity.Name` work |
| `ClockSkew` | ≤ 1–2 min | default 5 min extends token life |

## Recommendations
- [Official] Configure the authority and audience from configuration; never embed signing keys in code.
- [Official] Accept only the expected token type/algorithms when the issuer supports several (`ValidTypes`, `ValidAlgorithms`).
- [Official] Use `JsonWebTokenHandler` (default since .NET 8) rather than legacy `JwtSecurityTokenHandler` customizations.
- [Convention] Log authentication failures at debug level only (`OnAuthenticationFailed`), never the token itself.

## Pitfalls
- [Official] A symmetric key (`IssuerSigningKey = new SymmetricSecurityKey(...)`) checked into source = anyone can mint tokens.
- [Official] `ValidateLifetime = false` accepts expired tokens forever.
- [Official] With inbound claim mapping on, `roles` becomes `http://schemas.microsoft.com/ws/2008/06/identity/claims/role`; checks against `"roles"` silently fail.
- [Convention] Reading user ids from `ClaimTypes.NameIdentifier` while mapping is off returns null.

## Sources
- [Configure JWT bearer authentication in ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication) — ASP.NET Core 10 — 2026-11-23
- [JwtBearerOptions.MapInboundClaims](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authentication.jwtbearer.jwtbeareroptions.mapinboundclaims) — 2026-11-23
- [TokenValidationParameters](https://learn.microsoft.com/dotnet/api/microsoft.identitymodel.tokens.tokenvalidationparameters) — 2026-11-23
- [RFC 8725 JSON Web Token Best Current Practices](https://www.rfc-editor.org/rfc/rfc8725) — 2026-11-23
- [OWASP API2:2023 Broken Authentication](https://owasp.org/API-Security/editions/2023/en/0xa2-broken-authentication/) — 2026-11-23
