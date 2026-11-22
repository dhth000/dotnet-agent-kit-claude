# TDD loop

## RED
- Write **one** test for **one** behaviour, named `Method_Scenario_Expected`.
- Make it compile (add the empty method/type if needed), run it, and confirm it fails **for the right reason**: the assertion about the new behaviour, not a compile error, a null reference in setup, or a wrong test fixture.
- If it passes immediately, the behaviour already exists or the test is wrong — investigate before continuing.

## GREEN
- Write the minimum production code that makes the test pass; resist adding untested branches.
- When the test is correct, change the code, not the test.
- When you discover the test contradicts the specification (wrong expected value, wrong scenario), fix the test and **state the reason** in the summary/commit body.

## REFACTOR
- Improve names, remove duplication, extract methods — with every test green after each step.
- No new behaviour during refactor; new behaviour starts a new RED.

## Loop discipline
- Run the affected test project on every iteration (`dotnet test --project <tests> --filter-class ...`).
- Run the whole suite before committing.
- Commit at green, with the test and code together.

## Recovery: code written before the test
Do not throw the work away:
```bash
git stash push -m "impl-before-test" -- src/        # park the implementation
# write the failing test, run it, see RED for the right reason
git stash pop                                      # bring the implementation back
# run: GREEN; then refactor
```

## Legacy code without tests
1. Write **characterization tests** that pin the current outputs for representative inputs (even if they look wrong — record them).
2. Make the change; characterization tests show exactly what changed.
3. Replace characterization assertions with intention-revealing tests as behaviour is understood.

## Bug fixes
1. Reproduce the bug in a test (RED, failing because of the bug).
2. Fix; the test turns GREEN; keep it as a regression test.

## Recommendations
- [Team choice] Test-first for new behaviour and bug fixes. Reason: a test seen failing proves it can detect the defect.
- [Convention] One failing test at a time; small steps.
- [Convention] Characterization tests before modifying untested legacy code.
- [Convention] Never delete or weaken a failing assertion to reach green without documenting why the expectation was wrong.

## Pitfalls
- [Convention] RED caused by a compile error or broken fixture is not a valid RED.
- [Convention] Large GREEN steps that implement several behaviours at once leave untested code paths.
- [Convention] Refactoring while RED mixes two kinds of change and hides regressions.

## Sources
- [Unit testing best practices (.NET)](https://learn.microsoft.com/dotnet/core/testing/unit-testing-best-practices) — 2026-11-23
- [Unit testing C# with xUnit (test-first walkthrough)](https://learn.microsoft.com/dotnet/core/testing/unit-testing-csharp-with-xunit) — 2026-11-23
- [Martin Fowler: Test-Driven Development](https://martinfowler.com/bliki/TestDrivenDevelopment.html) — 2026-11-23
- [Michael Feathers: characterization testing (summary)](https://michaelfeathers.silvrback.com/characterization-testing) — 2026-11-23
- [git stash](https://git-scm.com/docs/git-stash) — 2026-11-23
