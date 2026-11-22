---
name: dotnet-testing
description: "Write and run .NET tests with xUnit v3 on Microsoft Testing Platform using a TDD loop: test-first red/green/refactor, characterization tests for legacy code, bug-reproduction tests, AAA naming, theories, FakeTimeProvider, running and filtering tests (dotnet test MTP syntax), scaffolding test projects, coverage and CRAP thresholds, migrating xUnit v2 to v3. USE FOR: adding unit tests, TDD a feature or bug fix, 'run only these tests', creating a test project, coverage reports, upgrading xunit to xunit.v3. DO NOT USE FOR: Testcontainers/WebApplicationFactory integration tests (use integration-testing), reviewing test suite quality (use code-review focus:tests), production code design (use csharp)."
license: MIT
metadata:
  status: stable
  sources: "SRC_MS/plugins/dotnet-test/skills/run-tests/** ; platform-detection/** ; filter-syntax/** ; scaffold-dotnet-test-project/** ; coverage-analysis/** ; crap-score/** ; SRC_MS/plugins/dotnet-test-migration/skills/migrate-xunit-to-xunit-v3/** ; SRC_AARON/skills/crap-analysis/SKILL.md (CI thresholds) (snapshot 2026-11-23)"
---
# .NET testing with xUnit v3 (TDD)

Always-on constraints: rule `testing.md`. Unit tests: `tests/ReferenceApp.UnitTests`. Invoke directly with `/dotnet-testing` to drive a TDD loop.

## When to use
- Implementing a feature or bug fix test-first.
- Adding tests to legacy code before changing it.
- Running a subset of tests, collecting coverage, or creating a test project.
- Migrating xUnit v2 projects to v3.

## Workflow: TDD loop (details: `references/tdd-loop.md`)
1. **RED** — write one test for one behaviour; run it; it must fail **for the expected reason** (assertion), not because it does not compile.
2. **GREEN** — write the minimum code to pass. If the test turns out to contradict the specification, fix the test and say why.
3. **REFACTOR** — improve names/structure with all tests green; no new behaviour.
4. Run the affected test project every loop; run the whole suite before committing.
5. Bug fix: first a test that reproduces the bug (red), then the fix.

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.UnitTests/Domain/OrderTests.cs#test-unit-aaa -->
```csharp
[Fact]
public void Place_WithTwoLines_SumsTotalAndRaisesOrderPlaced()
{
    // Arrange
    var lines = new[]
    {
        new OrderLineSpec("SKU-1", 2, new Money(10m, "EUR")),
        new OrderLineSpec("SKU-2", 1, new Money(5.5m, "EUR")),
    };

    // Act
    var order = Order.Place(Guid.NewGuid(), lines, _clock.GetUtcNow());

    // Assert
    order.Total.ShouldBe(new Money(25.5m, "EUR"));
    order.Status.ShouldBe(OrderStatus.AwaitingPayment);
    order.PlacedAt.ShouldBe(_clock.GetUtcNow());
    order.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<OrderPlacedDomainEvent>();
}
```

## Decision tree: which kind of test?
- Pure logic (domain, value objects, calculators) → unit test, no mocks.
- Use case touching EF Core/HTTP/broker → integration test with real dependencies (skill `integration-testing`).
- Saga/consumer logic → MassTransit test harness (skill `integration-testing`).
- Layering rules → architecture test (skill `clean-architecture`).
- Legacy code without tests → characterization test of current outputs first.

## Commands (SDK 10, MTP via `global.json`)
```bash
dotnet test                                              # whole solution
dotnet test --project tests/ReferenceApp.UnitTests       # one project
dotnet test --project tests/ReferenceApp.UnitTests --filter-class "*OrderTests"
dotnet test --project tests/ReferenceApp.UnitTests --filter-method "*MarkPaid*"
dotnet test --report-trx --coverage --coverage-output-format cobertura --results-directory TestResults
```

## Recommendations
- [Official] New test projects use `xunit.v3.mtp-v2` and run on Microsoft Testing Platform; set `"test": {"runner": "Microsoft.Testing.Platform"}` in `global.json` (SDK 10).
- [Official] Use `TestContext.Current.CancellationToken` in async tests.
- [Official] Use `FakeTimeProvider` for time; never sleep.
- [Team choice] Assertions with `Assert` or Shouldly; no FluentAssertions v8+. Reason: commercial license.
- [Convention] Names `Method_Scenario_Expected`; Arrange/Act/Assert; one behaviour per test.
- [Opinion] Coverage gates on changed code (CRAP ≤ 30 for new methods) rather than a global percentage. Alternative: a global line-coverage floor (e.g. 80%) when per-diff tooling is not available.

## Pitfalls
- [Official] Using VSTest `--filter "FullyQualifiedName~X"` syntax on an MTP xUnit v3 project fails; use `--filter-class`/`--filter-method`/`--filter-trait`/`--filter-query`.
- [Official] xUnit v3 rejects `async void` test methods; return `Task`.
- [Official] Mixing VSTest and MTP test projects in a solution with `test.runner = Microsoft.Testing.Platform` stops the VSTest ones from running.
- [Convention] Writing the implementation first and the test after ("test-after") often produces tests that cannot fail.
- [Convention] Weakening assertions to get green hides the defect.

## References
| Topic | File |
|---|---|
| xUnit v3 authoring: facts, theories, fixtures, output | [references/xunit-v3-authoring.md](references/xunit-v3-authoring.md) |
| TDD loop, characterization tests, bug reproduction | [references/tdd-loop.md](references/tdd-loop.md) |
| Running and filtering tests (MTP vs VSTest) | [references/run-and-filter.md](references/run-and-filter.md) |
| Creating a test project | [references/scaffold-test-project.md](references/scaffold-test-project.md) |
| Coverage, CRAP score, CI thresholds | [references/coverage-crap.md](references/coverage-crap.md) |
| Migrating xUnit v2 → v3 | [references/migrate-xunit-v2-to-v3.md](references/migrate-xunit-v2-to-v3.md) |

## Evidence
Sources at the end of each reference. A/B results: `docs/eval-results.md#dotnet-testing`.

## Project overlay
If `.dotnet-agent-kit/overlays/dotnet-testing.md` exists in the target repository, read it and apply it on top of this skill (e.g. test naming, required categories, coverage gates). Overlays never relax rule `security.md`.
