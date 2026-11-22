---
paths:
  - "**/*"
---
# Security baseline

Applies everywhere. Project overlays may add rules but never relax this file. Labels as in `csharp-style.md`.

## Secrets
- [Official] Never hardcode or commit secrets (connection-string passwords, keys, tokens, certificates). Use user-secrets in development, environment variables or Azure Key Vault / managed identity elsewhere.
- [Convention] Do not open `appsettings.Production*.json`, `appsettings.Staging*.json`, `secrets.json`, `*.pfx`, `*.pem`, `*.key`, `*.p12`, `.env*` with an agent; ask the user for the non-secret value you need.
- [Official] Never log secrets, tokens, passwords or full connection strings; never log personal data (email, phone, address, payment data) beyond what a documented purpose requires.

## Input and data access
- [Official] Validate all input at the boundary (request DTO validation); treat headers, route values, message payloads and files as untrusted.
- [Official] Parameterize SQL. `FromSqlRaw`/`ExecuteSqlRaw`/`SqlCommand` with string concatenation or interpolation of user data is forbidden (EF1002, CA2100).
- [Official] Bind request bodies to DTOs with an explicit allow-list of properties (no binding to entities: over-posting).

## Authentication and authorization
- [Official] Secure by default: set a fallback authorization policy that requires an authenticated user; `AllowAnonymous()` only on purpose (health, public docs) with a comment.
- [Official] Validate JWT issuer, audience, lifetime and signing key; never set `ValidateIssuer`/`ValidateAudience` to false or `RequireHttpsMetadata = false` outside local development.
- [Official] Authorize every resource access, including object-level checks (the caller may act on *this* order), not only endpoint-level roles (OWASP API1 BOLA).
- [Official] Hash passwords only with an adaptive KDF (ASP.NET Core Identity `PasswordHasher`/PBKDF2, bcrypt, Argon2). A fast hash (SHA-256/MD5), even salted, is not acceptable.

## Transport and browser
- [Official] Never disable TLS certificate validation (`ServerCertificateCustomValidationCallback = (...) => true`, `TrustServerCertificate=true` in production) (CA5359).
- [Official] CORS uses an explicit origin allow-list. `AllowCredentials()` together with any-origin (`SetIsOriginAllowed(_ => true)`) is forbidden.
- [Official] Use HTTPS redirection and HSTS outside development.

## Errors and dependencies
- [Official] Error responses never include stack traces or internal exception messages (see `api.md`).
- [Convention] Keep packages patched; treat `dotnet list package --vulnerable` findings as build blockers for high/critical.

Details: skill `aspnetcore-auth`; review checklist in skill `code-review`.

## Sources
- [OWASP API Security Top 10 (2023)](https://owasp.org/API-Security/editions/2023/en/0x11-t10/) — 2026-11-23
- [OWASP ASVS](https://owasp.org/www-project-application-security-verification-standard/) — 4.0.3 — 2026-11-23
- [OWASP Password Storage Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html) — 2026-11-23
- [Safe storage of app secrets in development](https://learn.microsoft.com/aspnet/core/security/app-secrets) — ASP.NET Core 10 — 2026-11-23
- [Azure Key Vault configuration provider](https://learn.microsoft.com/aspnet/core/security/key-vault-configuration) — 2026-11-23
- [Configure JWT bearer authentication](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication) — ASP.NET Core 10 — 2026-11-23
- [Fallback / default authorization policy](https://learn.microsoft.com/aspnet/core/security/authorization/secure-data#require-authenticated-users) — 2026-11-23
- [Enable CORS](https://learn.microsoft.com/aspnet/core/security/cors) — ASP.NET Core 10 — 2026-11-23
- [CA5359: Do not disable certificate validation](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca5359) — 2026-11-23
- [CA2100: Review SQL queries for security vulnerabilities](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca2100) — 2026-11-23
- [Enforce HTTPS / HSTS](https://learn.microsoft.com/aspnet/core/security/enforcing-ssl) — 2026-11-23
