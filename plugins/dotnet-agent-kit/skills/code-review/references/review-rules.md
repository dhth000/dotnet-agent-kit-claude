# Review rule catalog

Severity: **Critical** (exploitable or data loss) · **High** (likely production incident) · **Medium** (bug risk / maintainability cost) · **Low** (minor). Label: evidence basis (see `docs/` evidence policy). Thresholds marked [Opinion] are heuristics that overlays may change.

## COR — correctness
| ID | Signal (threshold) | Why | Severity | Label | Do not report when |
|---|---|---|---|---|---|
| COR01 | Exception swallowed on a write path (`catch { }`, `catch (Exception) { log; }` then continue) | data silently not saved | High | [Convention] | boundary handler that converts to a response/fault and rethrows or records failure |
| COR02 | Consumer/handler not idempotent (side effect repeated on redelivery) | at-least-once delivery duplicates effects | High | [Official] | inbox + domain state check both present |
| COR03 | `double`/`float` for money or quantities that must be exact | rounding errors | High | [Official] | scientific values where approximation is intended |
| COR04 | `DateTime.Now`/`UtcNow` in business logic | untestable, timezone bugs | Medium | [Official] | logging timestamps; tests' deadlines |
| COR05 | `[Required]` on non-nullable value type in a request DTO | validation never fires | Medium | [Official] | property is nullable (`Guid?`) |
| COR06 | Missing `await` / fire-and-forget task without error handling | lost exceptions, work after response | High | [Official] | `BackgroundService` loop with try/catch |

## SEC — security
| ID | Signal | Why | Severity | Label | Do not report when |
|---|---|---|---|---|---|
| SEC01 | Hardcoded secret (password/key/token/connection string with credentials) in source or committed config | credential leak | Critical | [Official] | obvious placeholders (`<secret>`, `change-me`) in examples, `.env.example` |
| SEC02 | SQL built by concatenation/interpolation into `FromSqlRaw`/`ExecuteSqlRaw`/`SqlCommand` | SQL injection (EF1002, CA2100) | Critical | [Official] | `FromSql($"...")`/`SqlQuery($"...")` interpolated overloads (parameterized) |
| SEC03 | TLS certificate validation disabled (`ServerCertificateCustomValidationCallback => true`, `TrustServerCertificate=true` outside local dev) | MITM | Critical | [Official] | test projects / local container connection strings |
| SEC04 | CORS any-origin **combined with** credentials (`SetIsOriginAllowed(_ => true)` + `AllowCredentials()`) | cross-site requests with user cookies | Critical | [Official] | — |
| SEC05 | CORS `AllowAnyOrigin()` **without** credentials on a bearer-token API | low risk: browsers do not attach bearer tokens automatically | Low | [Official] | public, read-only APIs by design |
| SEC06 | Password stored with a fast hash (MD5/SHA-1/SHA-256, salted or not) or reversible encryption | offline cracking | Critical | [Official] | ASP.NET Core Identity `PasswordHasher`, PBKDF2 with high iterations, bcrypt, Argon2 |
| SEC07 | Endpoint/handler without authorization where the fallback policy is absent, or `AllowAnonymous` on a sensitive action | unauthenticated access | High | [Official] | health, OpenAPI JSON, login endpoints marked deliberately |
| SEC08 | Object-level check missing (load by id from route, no ownership/tenant check) | BOLA (OWASP API1) | High | [Official] | resource is public or caller is admin-only by policy |
| SEC09 | JWT validation weakened (`ValidateIssuer/Audience/Lifetime=false`, `RequireHttpsMetadata=false` in prod) | forged/foreign tokens accepted | Critical | [Official] | local development configuration only |
| SEC10 | Logging tokens, passwords, full connection strings or personal data | data leak | High | [Official] | ids/hashed values |
| SEC11 | Stack trace / exception message returned to client | information disclosure | Medium | [Official] | Development environment only |
| SEC12 | Mass assignment: binding request bodies to EF entities | over-posting | High | [Official] | — |

## ARC — architecture
| ID | Signal | Why | Severity | Label | Do not report when |
|---|---|---|---|---|---|
| ARC01 | Domain references EF Core/MassTransit/ASP.NET Core | layering violation | Medium | [Convention] | the repo documents a different architecture (overlay) |
| ARC02 | Application references Infrastructure/Api | dependency inversion broken | Medium | [Convention] | same as above |
| ARC03 | Business rules in endpoint/controller/consumer | duplicated logic across entry points | Medium | [Convention] | trivial mapping/validation |
| ARC04 | Entity returned from API | leaks schema, over-posting | Medium | [Convention] | — |
| ARC05 | Mediator/command-bus or generic repository introduced | conflicts with kit decisions (no CQRS, DbContext as UoW) | Low | [Team choice] | the repository already uses it consistently (local pattern wins) |

## TST — tests
| ID | Signal | Why | Severity | Label | Do not report when |
|---|---|---|---|---|---|
| TST01 | New behaviour/bug fix without a test | regression risk | Medium | [Convention] | pure refactor with existing coverage |
| TST02 | Test without assertion / always-true assertion | false confidence | High | [Convention] | test asserts via `Should.Throw`/`Assert.Throws` |
| TST03 | `Thread.Sleep`/fixed `Task.Delay` for synchronization | flaky, slow | Medium | [Official] | bounded polling loops with deadline |
| TST04 | Mocked `DbContext`/EF in-memory provider used to test queries | misses SQL behaviour | Medium | [Official] | unit tests that do not touch queries |
| TST05 | FluentAssertions v8+ added | commercial license | Low | [Team choice] | license purchased (overlay) |
| TST06 | Tests depend on order/shared mutable state | flaky | High | [Convention] | state reset per test (Respawn, fresh fixtures) |

## PRF — performance
| ID | Signal | Why | Severity | Label | Do not report when |
|---|---|---|---|---|---|
| PRF01 | `new HttpClient()` per call / static client without `PooledConnectionLifetime` | socket exhaustion / stale DNS | High | [Official] | `IHttpClientFactory` used |
| PRF02 | Unbounded list endpoint/query (no `Take`/page) | memory/latency spikes | High | [Official] | small fixed reference tables (documented) |
| PRF03 | N+1 (query in loop, lazy loading) | DB round trips × rows | High | [Official] | loop bounded by a small constant |
| PRF04 | Unbounded parallelism (`Task.WhenAll` over user-sized input) | resource exhaustion | Medium | [Official] | input size bounded |

## ASY — async/.NET runtime
| ID | Signal | Why | Severity | Label | Do not report when |
|---|---|---|---|---|---|
| ASY01 | `.Result`, `.Wait()`, `.GetAwaiter().GetResult()` outside `Main` | deadlock / thread-pool starvation (VSTHRD002) | High | [Official] | `Main`/top-level statements, already-completed tasks proven by code |
| ASY02 | `CancellationToken` available but not passed (CA2016) | wasted work after client abort | Low | [Official] | API without a token overload |
| ASY03 | `async void` (not an event handler) | crashes process (VSTHRD100) | High | [Official] | UI event handlers (n/a here) |
| ASY04 | `DbContext` used by concurrent tasks | not thread-safe | High | [Official] | separate contexts per task |
| ASY05 | Captive dependency (scoped/transient captured by singleton/hosted service) | stale/shared state, leaks | High | [Official] | resolved via `IServiceScopeFactory` per operation |

## EFC — EF Core
| ID | Signal | Why | Severity | Label | Do not report when |
|---|---|---|---|---|---|
| EFC01 | Tracked queries for read-only entity results on hot paths | memory/CPU | Low | [Official] | scalar/DTO projections |
| EFC02 | Filtering/paging after materialization | full table loads | High | [Official] | — |
| EFC03 | Missing concurrency token on concurrently edited aggregate | lost updates | Medium | [Official] | single-writer data |
| EFC04 | User-opened transaction with `EnableRetryOnFailure` not wrapped in execution strategy | runtime exception / partial retries | High | [Official] | no retry strategy configured |
| EFC05 | `Database.Migrate()` at startup in production code paths | races between replicas, unreviewed schema changes | Medium | [Team choice] | development-only branch |
| EFC06 | Remote call or publish while a transaction is open | long locks, dual write | High | [Convention] | publish through outbox |

## CMP — compatibility
| ID | Signal | Why | Severity | Label | Do not report when |
|---|---|---|---|---|---|
| CMP01 | Migration contains `DropColumn` + `AddColumn` for what is a rename | **data loss** | Critical | [Official] | genuinely new column + intentional drop documented |
| CMP02 | Edited migration that is already committed/applied | environments diverge | High | [Convention] | migration added in this same unmerged branch |
| CMP03 | Required column added to a populated table without default/backfill | deploy failure | High | [Official] | table known empty |
| CMP04 | Message contract renamed/removed/retyped member or type | consumers break | High | [Convention] | new contract type introduced alongside |
| CMP05 | Public API route/field removed or semantics changed without a new version | client break | High | [Official] | unreleased endpoint |

## MSG — messaging
| ID | Signal | Why | Severity | Label | Do not report when |
|---|---|---|---|---|---|
| MSG01 | Publish not via outbox on a write path (`IBus.Publish`, publish before/after `SaveChanges`) | dual write | High | [Official] | read-only flows |
| MSG02 | Endpoint without explicit retry / unbounded retry | stuck queues or lost messages | Medium | [Official] | retry configured globally (callback) |
| MSG03 | Saga event not handled in all states it can arrive in | faults | Medium | [Official] | `Ignore`/`OnMissingInstance` present |
| MSG04 | Redis key written without TTL / `KEYS` command used | memory growth / blocking Redis | Medium | [Official] | intentionally persistent keys documented |

## OBS — observability
| ID | Signal | Why | Severity | Label | Do not report when |
|---|---|---|---|---|---|
| OBS01 | String interpolation in log calls | lost structure, allocations | Low | [Official] | — |
| OBS02 | Errors logged without exception object | lost stack trace | Low | [Convention] | — |
| OBS03 | Logging whole request/message payloads | PII leakage | Medium | [Convention] | payload proven non-sensitive |

## DEP — dependencies
| ID | Signal | Why | Severity | Label | Do not report when |
|---|---|---|---|---|---|
| DEP01 | Floating version (`*`, open range) or `Version` on `PackageReference` under CPM | irreproducible builds / NU1008 | Medium | [Official] | — |
| DEP02 | New package with known vulnerability (`dotnet list package --vulnerable`) | exploitable dependency | High | [Official] | advisory not applicable (documented) |
| DEP03 | Package with commercial license added without decision (FluentAssertions 8+, AutoMapper 15+, MassTransit 9+) | legal/cost | Medium | [Team choice] | license documented in overlay |
| DEP04 | Major version bump mixed with feature changes | review blind spot | Low | [Convention] | — |

(.NET restore is reproducible through CPM + exact versions; do not demand npm-style lock files. `packages.lock.json` is optional.)

## MNT — maintainability
| ID | Signal | Why | Severity | Label | Do not report when |
|---|---|---|---|---|---|
| MNT01 | Method > 60 lines or > 5 parameters | hard to test/change | Low | [Opinion] Alternative: cyclomatic complexity/CRAP from tooling | generated code, mapping tables, overlay sets other thresholds |
| MNT02 | Class > 500 lines mixing unrelated responsibilities | change risk | Low | [Opinion] Alternative: cohesion review per feature | generated/migration files |
| MNT03 | Duplicated logic across files (same algorithm copied) | divergent fixes | Low | [Convention] | trivial snippets |
| MNT04 | Refactor mixed with behaviour change in one diff | hard to review | Low | [Convention] | — |

(There is intentionally no rule requiring OpenAPI UI in production.)

## Sources
- [OWASP API Security Top 10 2023](https://owasp.org/API-Security/editions/2023/en/0x11-t10/) — 2026-11-23
- [OWASP ASVS 4.0.3](https://owasp.org/www-project-application-security-verification-standard/) — 2026-11-23
- [OWASP Password Storage Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html) — 2026-11-23
- [Enable CORS: credentials and any origin](https://learn.microsoft.com/aspnet/core/security/cors#credentials-in-cross-origin-requests) — 2026-11-23
- [.NET code quality rules (CA)](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/) — 2026-11-23
- [vs-threading analyzers](https://github.com/microsoft/vs-threading/blob/main/doc/analyzers/index.md) — 2026-11-23
- [EF Core managing migrations (renames)](https://learn.microsoft.com/ef/core/managing-schemas/migrations/managing) — 2026-11-23
- [MassTransit transactional outbox](https://masstransit.io/documentation/patterns/transactional-outbox) — 2026-11-23
- [Central Package Management](https://learn.microsoft.com/nuget/consume-packages/central-package-management) — 2026-11-23
