# Production-risk checklist (what analyzers do not catch)

For each item: signal → how to verify → do not report when → fix. Commands use `rg`; without ripgrep use `git grep -n -E`.

| # | Risk | Verify | Do not report when | Fix |
|---|---|---|---|---|
| 1 | HTTP without timeout / `HttpClient` per call | `rg -n "new HttpClient\(" --type cs`; check registrations for `AddHttpClient`/`AddStandardResilienceHandler` | typed client via factory with resilience handler | `IHttpClientFactory` + typed client + timeouts (skill `aspnetcore-webapi`) |
| 2 | N+1 queries | read loops over query results; `rg -n "foreach.*await .*(FirstOrDefault|Single|Load)Async" --type cs`; lazy loading `rg -n "UseLazyLoadingProxies"` | loop over small constant set | `Include`/projection/batch query (skill `efcore`) |
| 3 | Unpaginated list | endpoints returning collections; queries without `Take` | fixed small lookup tables | page/keyset + max page size |
| 4 | External call or publish inside a transaction | `BeginTransaction` blocks containing `HttpClient`/`Publish`/`Send` | publish via outbox | move side effects out; use outbox |
| 5 | Dangerous migration | `git diff --name-only <base> -- '**/Migrations/*.cs'` then read for `DropColumn`, `DropTable`, `AlterColumn` (type narrowing), `nullable: false` without default | new table only | rename ops, expand/contract, defaults (skill `efcore`) |
| 6 | Redis key without TTL / `KEYS` | `rg -n "StringSet(Async)?\(|KeyExpire|\.Keys\(|KEYS " --type cs` | HybridCache with explicit options | TTL + jitter; `SCAN` |
| 7 | Non-idempotent consumer / no retry or DLQ | consumers' side effects; `UseMessageRetry` presence | inbox + state check + retry configured | skill `masstransit` |
| 8 | Swallowed exception on a write path | `rg -n "catch\s*(\(Exception[^)]*\))?\s*\{\s*\}" --type cs`; catch blocks that log and continue after `SaveChanges`/publish failure | top-level handlers that translate and rethrow | rethrow or return failure explicitly |
| 9 | Logging payloads/PII/secrets | `rg -n "Log(Information|Debug|Warning|Error).*(Request|Body|Password|Token|Email)" --type cs` | ids only | log ids; redact |
| 10 | Money as `double`/`float` | `rg -n "(double|float)\s+\w*(Price|Amount|Total|Balance)" --type cs` | — | `decimal` with precision |
| 11 | `[Required]` on non-nullable value type | `rg -n -A1 "\[Required\]" --type cs` and check the property type | nullable type | `T?` + `[Required]` |
| 12 | Endpoint missing authorization | list `Map(Get|Post|Put|Delete|Patch)` / controllers; check `RequireAuthorization`/`[Authorize]` and fallback policy | fallback policy requires auth and endpoint is not anonymous | policy per endpoint + fallback policy |

## Recommendations
- [Convention] Verify each item with the command or by reading the code; never report from the pattern alone.
- [Convention] Record the command used in the finding's Source column (`tool: rg`).
- [Convention] Skip items that do not apply to the stack in the diff and list them under "Not applicable".

## Pitfalls
- [Convention] Regex hits in tests, samples or generated code are usually false positives; check the path.
- [Convention] Reporting a missing index from one file without checking migrations or model configuration.

## Sources
- [Make HTTP requests using IHttpClientFactory](https://learn.microsoft.com/aspnet/core/fundamentals/http-requests) — 2026-11-23
- [EF Core efficient querying](https://learn.microsoft.com/ef/core/performance/efficient-querying) — 2026-11-23
- [Redis KEYS warning](https://redis.io/docs/latest/commands/keys/) — 2026-11-23
- [MassTransit exceptions and retry](https://masstransit.io/documentation/concepts/exceptions) — 2026-11-23
- [Logging guidance: avoid sensitive data](https://learn.microsoft.com/dotnet/core/extensions/logging-library-authors) — 2026-11-23
- [ripgrep user guide](https://github.com/BurntSushi/ripgrep/blob/master/GUIDE.md) — 2026-11-23
