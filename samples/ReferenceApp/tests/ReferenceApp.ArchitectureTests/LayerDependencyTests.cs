using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using ReferenceApp.Application.Orders;
using ReferenceApp.Contracts.Orders;
using ReferenceApp.Domain.Orders;
using ReferenceApp.Infrastructure.Persistence;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;

namespace ReferenceApp.ArchitectureTests;

// <snippet:architecture-tests>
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
// </snippet:architecture-tests>
