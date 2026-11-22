# Service-to-service: OAuth2 client credentials

The ReferenceApp does not call a protected downstream API, so this reference has no compiled snippet; follow the official samples linked below.

## Flow
1. Caller app registration has an **application permission** (app role, e.g. `Payments.Charge`) on the called API, granted by an admin.
2. Caller acquires a token for scope `api://<called-api>/.default` with its own credential (certificate, managed identity, or workload identity federation; client secret only as last resort).
3. Caller sends `Authorization: Bearer <token>`; called API validates audience and requires the app role in `roles`.

## Implementation options
| Option | When |
|---|---|
| Microsoft.Identity.Web token acquisition (`AddTokenAcquisition`, downstream API / authorization header provider) | ASP.NET Core service calling Entra-protected APIs |
| `Azure.Identity` `DefaultAzureCredential` / `ManagedIdentityCredential` `GetTokenAsync` | running in Azure with managed identity |
| MSAL `ConfidentialClientApplication.AcquireTokenForClient` | non-ASP.NET hosts, full control |

## Recommendations
- [Official] Cache tokens (Microsoft.Identity.Web/MSAL caches in memory by default); never request a new token per call.
- [Official] Prefer managed identity or certificates over client secrets.
- [Official] Request `.default` scope for client credentials; the token carries the granted app roles.
- [Official] The called API checks the `roles` claim (application permission), not `scp`.
- [Convention] Attach the token in a `DelegatingHandler` on the typed `HttpClient`, next to the resilience handler (skill `aspnetcore-webapi`).

## Pitfalls
- [Official] Using a user's delegated token for background jobs (it expires, and the job runs with user privileges).
- [Official] Client secrets committed to configuration files.
- [Convention] Retrying 401 responses blindly; refresh the token once, then fail.

## Sources
- [Microsoft identity platform and the OAuth 2.0 client credentials flow](https://learn.microsoft.com/entra/identity-platform/v2-oauth2-client-creds-grant-flow) — 2026-11-23
- [Daemon app that calls web APIs: acquire a token](https://learn.microsoft.com/entra/identity-platform/scenario-daemon-acquire-token) — 2026-11-23
- [A web API that calls web APIs (Microsoft.Identity.Web)](https://learn.microsoft.com/entra/identity-platform/scenario-web-api-call-api-app-configuration) — 2026-11-23
- [Managed identities for Azure resources](https://learn.microsoft.com/entra/identity/managed-identities-azure-resources/overview) — 2026-11-23
- [RFC 6749 §4.4 Client Credentials Grant](https://www.rfc-editor.org/rfc/rfc6749#section-4.4) — 2026-11-23
