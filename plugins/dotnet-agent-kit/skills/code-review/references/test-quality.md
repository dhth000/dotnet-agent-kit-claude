# Test quality and testability (.NET / xUnit)

## Anti-pattern catalog
| Severity | Anti-pattern | Look for |
|---|---|---|
| Critical | No assertion | test body executes code but never asserts (`Assert.*`, `Should*`, `Should.Throw`) |
| Critical | Always-true / self-referential assertion | `Assert.True(true)`, `x.ShouldBe(x)`, expected computed from actual |
| Critical | Swallowed exception | `try { act } catch { }` in a test; `Assert.Fail` only in `catch` instead of `Assert.Throws`/`Should.Throw` |
| Critical | Missing `await` on async assertion | `Should.ThrowAsync(...)` / `Assert.ThrowsAsync(...)` not awaited |
| High | Flaky timing | `Thread.Sleep`, fixed `Task.Delay` used to wait for work |
| High | Order dependency | static/shared mutable state, data not reset between tests |
| High | Over-mocking / implementation coupling | more setup than assertions; verifying exact call sequences; reflection on privates |
| High | Broad exception assertion | `Assert.Throws<Exception>` |
| High | Weak oracle | asserting `result != old` instead of the exact expected value |
| Medium | Duplicated tests | ≥ 3 near-identical facts → `[Theory]` |
| Medium | Poor names / giant tests | `Test1`; > ~30 lines testing several behaviours |
| Low | Magic values, unused setup, print debugging, undisposed resources | — |

## Testability: static dependencies
| Static | Replace with |
|---|---|
| `DateTime.Now/UtcNow`, `DateTimeOffset.UtcNow`, `Stopwatch` for timeouts | `TimeProvider` (+ `FakeTimeProvider` in tests) |
| `new HttpClient()` | `IHttpClientFactory` / typed client |
| `File.*`, `Directory.*` | `System.IO.Abstractions` (`IFileSystem`) or a narrow port |
| `Environment.GetEnvironmentVariable` | `IConfiguration` / Options |
| `Console.*`, `Process.Start` | small injected wrapper interface |

Search: `rg -n "DateTime\.(Utc)?Now|DateTimeOffset\.(Utc)?Now|new HttpClient\(|File\.|Directory\.|Environment\.GetEnvironmentVariable|Process\.Start" --type cs -g '!**/tests/**'`.

## Recommendations
- [Convention] Rate severity by false confidence first (tests that cannot fail), then flakiness, then maintainability.
- [Official] Prefer built-in abstractions (`TimeProvider`, `IHttpClientFactory`) over custom wrappers.
- [Convention] Report sound tests too in a suite audit ("N tests reviewed, M findings") so the verdict is calibrated.
- [Convention] Suggest a concrete stronger oracle (exact expected value) for each weak assertion.

## Pitfalls
- [Convention] Flagging bounded polling with a deadline as `Task.Delay` flakiness.
- [Convention] Recommending wrappers when the code already injects `TimeProvider`.

## Sources
- [Unit testing best practices](https://learn.microsoft.com/dotnet/core/testing/unit-testing-best-practices) — 2026-11-23
- [TimeProvider and FakeTimeProvider](https://learn.microsoft.com/dotnet/standard/datetime/timeprovider-overview) — 2026-11-23
- [System.IO.Abstractions](https://github.com/TestableIO/System.IO.Abstractions) — 2026-11-23
- [xUnit.net assertions (Assert.Throws)](https://xunit.net/docs/getting-started/v3/getting-started) — 2026-11-23
- Port: SRC_MS/plugins/dotnet-test/skills/test-anti-patterns (catalog, .NET rows), detect-static-dependencies, generate-testability-wrappers (snapshot 2026-11-23)
