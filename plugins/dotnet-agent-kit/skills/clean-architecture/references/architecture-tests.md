# Architecture tests

Encode the dependency rule as tests so a wrong `ProjectReference` or `using` fails CI.

## Library choice (verified 2026-11-23)
- `TngTech.ArchUnitNET` (0.13.5) — actively released; fluent rules over types/namespaces. Used by the ReferenceApp.
- `NetArchTest.Rules` (1.3.2) — no release in years; avoid for new projects.
- Plain reflection (`Assembly.GetReferencedAssemblies()`) — zero dependencies, enough for project-level rules.

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.ArchitectureTests/LayerDependencyTests.cs#architecture-tests -->
```csharp
public sealed class LayerDependencyTests
{
    private static readonly Assembly DomainAssembly = typeof(Order).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(OrderService).Assembly;
    private static readonly Assembly ContractsAssembly = typeof(OrderPlaced).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(OrderingDbContext).Assembly;
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;

    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(DomainAssembly, ApplicationAssembly, ContractsAssembly, InfrastructureAssembly, ApiAssembly)
        .Build();

    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("MassTransit")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("ReferenceApp.Application")]
    [InlineData("ReferenceApp.Infrastructure")]
    public void Domain_DoesNotReference(string forbidden)
    {
        DomainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ShouldNotContain(name => name.StartsWith(forbidden, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("ReferenceApp.Infrastructure")]
    [InlineData("ReferenceApp.Api")]
    [InlineData("MassTransit")]
    [InlineData("Microsoft.AspNetCore")]
    public void Application_DoesNotReference(string forbidden)
    {
        ApplicationAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ShouldNotContain(name => name.StartsWith(forbidden, StringComparison.Ordinal));
    }

    [Fact]
    public void Contracts_HaveNoDependencies()
    {
        ContractsAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ShouldAllBe(name => name.StartsWith("System", StringComparison.Ordinal) || name == "netstandard");
    }

    [Fact]
    public void Endpoints_DoNotUseDbContextDirectly()
    {
        var rule = Types().That().ResideInNamespace("ReferenceApp.Api.Endpoints")
            .Should().NotDependOnAny(Types().That().Are(typeof(OrderingDbContext)))
            .Because("endpoints stay thin and call application services");

        rule.HasNoViolations(Architecture).ShouldBeTrue(string.Join(Environment.NewLine,
            rule.Evaluate(Architecture).Where(r => !r.Passed).Select(r => r.Description)));
    }
}
```

## What to test
1. Domain references no infrastructure packages and no other layer.
2. Application references neither Infrastructure nor Api, nor MassTransit/ASP.NET Core.
3. Contracts reference only the BCL.
4. Endpoints do not use `DbContext` directly (thin endpoints).
5. Optional: types in `*.Infrastructure` are `internal` or `sealed`; consumers live in `Infrastructure.Messaging`.

## Recommendations
- [Convention] Test referenced assemblies for project-level rules (fast, no false positives from unused `using`s).
- [Convention] Use ArchUnitNET rules for type-level rules (namespace dependencies, naming, sealing).
- [Convention] Load assemblies via a type anchor (`typeof(Order).Assembly`), never by file path.
- [Opinion] Keep architecture tests in their own project. Alternative: a folder in the unit-test project for small services.

## Pitfalls
- [Convention] `GetReferencedAssemblies()` lists only assemblies actually used by compiled IL; a reference that is declared but unused is invisible — pair with ArchUnitNET or a csproj check if that matters.
- [Convention] Rules on namespaces break silently after a namespace rename; assert that the filtered type set is not empty.

## Sources
- [ArchUnitNET](https://github.com/TNG/ArchUnitNET) — 0.13.5 — 2026-11-23
- [TngTech.ArchUnitNET on NuGet](https://www.nuget.org/packages/TngTech.ArchUnitNET) — 2026-11-23
- [NetArchTest.Rules on NuGet (last release)](https://www.nuget.org/packages/NetArchTest.Rules) — 1.3.2 — 2026-11-23
- [Assembly.GetReferencedAssemblies](https://learn.microsoft.com/dotnet/api/system.reflection.assembly.getreferencedassemblies) — 2026-11-23
