---
paths:
  - "tests/**"
  - "**/*Tests*/**"
---
# Testing

Labels as in `csharp-style.md`.

## Framework
- [Team choice] Use xUnit v3 (`xunit.v3.mtp-v2`) on Microsoft Testing Platform for new test projects. Reason: one framework across repos; v2 projects get migrated.
- [Team choice] Assert with `Assert` or Shouldly. Do not add FluentAssertions v8+. Reason: it requires a commercial license for commercial use.
- [Official] Pass `TestContext.Current.CancellationToken` to async calls in tests.

## Workflow
- [Team choice] Test-first for new behaviour and bug fixes: write the failing test, see it fail for the right reason, then implement. Reason: proves the test can detect the defect.
- [Convention] A bug fix starts with a test that reproduces the bug.
- [Convention] Before changing untested legacy code, add characterization tests for its current behaviour.
- [Convention] Run the affected test project on every change and the whole suite before committing.

## Shape
- [Convention] Name tests `Method_Scenario_ExpectedResult`.
- [Convention] Arrange / Act / Assert, one behaviour per test; `[Theory]` for data variations.
- [Official] Tests are independent of execution order and of each other's data; reset shared state (Respawn) or create unique data.
- [Official] No `Thread.Sleep`; control time with `FakeTimeProvider`; poll with a timeout when waiting for async processing.

## Test doubles
- [Official] Do not mock `DbContext`/`DbSet` or use the EF in-memory provider to test queries; run integration tests against the real engine with Testcontainers.
- [Convention] Mock only boundaries you do not own (payment gateway, e-mail, clock, identity provider); prefer fakes over deep mock setups.
- [Official] Integration tests use `WebApplicationFactory<Program>` and replace only external boundaries (auth handler, clock, third-party HTTP).
- [Convention] Pin container images explicitly in Testcontainers builders.

## Quality
- [Convention] Assert observable outcomes (HTTP status, persisted state, published message), not private implementation details.
- [Convention] Never weaken or delete an assertion to make a test pass; fix the code or document why the expectation was wrong.
- [Opinion] Gate coverage per changed code (e.g. CRAP score / coverage on modified files) rather than a global percentage. Alternative: a global line-coverage floor when the team lacks per-diff tooling.

Details: skills `dotnet-testing` and `integration-testing`.

## Sources
- [xUnit.net v3 getting started](https://xunit.net/docs/getting-started/v3/getting-started) — 4.0 — 2026-11-23
- [Microsoft Testing Platform support in xUnit.net v3](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform) — 2026-11-23
- [Unit testing best practices](https://learn.microsoft.com/dotnet/core/testing/unit-testing-best-practices) — .NET 10 — 2026-11-23
- [Integration tests in ASP.NET Core](https://learn.microsoft.com/aspnet/core/test/integration-tests) — ASP.NET Core 10 — 2026-11-23
- [Choosing a testing strategy (EF Core)](https://learn.microsoft.com/ef/core/testing/choosing-a-testing-strategy) — EF Core 10 — 2026-11-23
- [FakeTimeProvider](https://learn.microsoft.com/dotnet/api/microsoft.extensions.time.testing.faketimeprovider) — 2026-11-23
- [Testcontainers for .NET](https://dotnet.testcontainers.org/) — 4.17 — 2026-11-23
- [Fluent Assertions license (NuGet)](https://www.nuget.org/packages/FluentAssertions) — 8.x — 2026-11-23
