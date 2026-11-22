# xUnit v3 authoring

## Building blocks
| Need | xUnit v3 |
|---|---|
| Single case | `[Fact]` |
| Data variations | `[Theory]` + `[InlineData]` / `[MemberData]` / `TheoryData<T>` |
| Per-test setup/teardown | constructor / `IAsyncLifetime` (`ValueTask InitializeAsync`, `DisposeAsync`) |
| Shared per class | `IClassFixture<T>` |
| Shared per collection | `[Collection]` + `ICollectionFixture<T>` |
| Shared per assembly | `[assembly: AssemblyFixture(typeof(T))]` (new in v3) |
| Cancellation / output | `TestContext.Current.CancellationToken`, `TestContext.Current.TestOutputHelper` or `ITestOutputHelper` |
| Skip at runtime | `Assert.Skip(...)` / `[Fact(Skip = ...)]` |
| Parallelism | collections run in parallel; `[assembly: Parallelization(...)]` (`CollectionBehavior.DisableTestParallelization` is obsolete in 4.x) |

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.UnitTests/Domain/MoneyTests.cs#test-theory -->
```csharp
[Theory]
[InlineData(-0.01, "EUR")]
[InlineData(10, "")]
[InlineData(10, "EURO")]
public void Constructor_InvalidInput_ThrowsDomainException(decimal amount, string currency)
{
    Should.Throw<DomainException>(() => new Money(amount, currency));
}
```

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.UnitTests/Domain/OrderTests.cs#test-idempotent-domain -->
```csharp
[Fact]
public void MarkPaid_CalledTwice_SecondCallIsNoOp()
{
    var order = NewOrder();

    var first = order.MarkPaid();
    var second = order.MarkPaid();

    first.ShouldBeTrue();
    second.ShouldBeFalse();
    order.Status.ShouldBe(OrderStatus.Paid);
}
```

## Recommendations
- [Official] Test projects are executables (`OutputType Exe`); set it once in `tests/Directory.Build.props`.
- [Official] Use `IAsyncLifetime` for async setup instead of blocking in constructors.
- [Official] Use assembly fixtures for expensive shared resources (containers) and disable parallelization only where tests share mutable state.
- [Convention] Global usings for `Xunit` and `Shouldly` in test projects.
- [Convention] Prefer `TheoryData<T>` for strongly typed member data.

## Pitfalls
- [Official] Blocking on async in constructors (`.Result`) deadlocks or hides exceptions; use `IAsyncLifetime`.
- [Official] Static mutable state in test classes leaks between parallel tests.
- [Convention] Theories with a dozen parameters hide intent; split into named facts.

## Sources
- [xUnit.net v3 getting started](https://xunit.net/docs/getting-started/v3/getting-started) — 4.0 — 2026-11-23
- [Shared context between tests (fixtures)](https://xunit.net/docs/shared-context) — 2026-11-23
- [What is new in xUnit.net v3](https://xunit.net/docs/getting-started/v3/whats-new) — 2026-11-23
- [Running tests in parallel](https://xunit.net/docs/running-tests-in-parallel) — 2026-11-23
- [Shouldly documentation](https://docs.shouldly.org/) — 4.3 — 2026-11-23
