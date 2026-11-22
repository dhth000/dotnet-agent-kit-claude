# Layers and dependencies

| Project | May reference | Must not reference |
|---|---|---|
| `*.Domain` | nothing (BCL only) | EF Core, MassTransit, ASP.NET Core, Application, Infrastructure |
| `*.Contracts` | nothing | everything else |
| `*.Application` | Domain, Contracts, abstractions (`Microsoft.EntityFrameworkCore` for `DbSet`, `Microsoft.Extensions.Caching.Hybrid`, Logging abstractions) | Infrastructure, Api, MassTransit, ASP.NET Core |
| `*.Infrastructure` | Application (and transitively Domain/Contracts), EF providers, MassTransit, Redis, HTTP | Api |
| `*.Migrations.<Provider>` | Infrastructure, `Microsoft.EntityFrameworkCore.Design` (PrivateAssets) | Api |
| `*.Api` | Application, Infrastructure (composition only) | — |

The host composes layers; each layer contributes one `Add<Layer>()` extension:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Application/DependencyInjection.cs#di-add-layer -->
```csharp
public static class DependencyInjection
{
    /// <summary>Each layer exposes one Add* extension; Program.cs composes them.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<OrderService>();
        return services;
    }
}
```

## Ports and adapters
- Port = interface owned by the consumer (Application): `IOrderingDbContext`, `IIntegrationEventPublisher`, `IPaymentGateway`.
- Adapter = implementation in Infrastructure: `OrderingDbContext`, `MassTransitIntegrationEventPublisher`, `PaymentGatewayClient`.
- Ports speak the domain's language (`ChargeAsync(orderId, Money)`), not the vendor's (no `HttpResponseMessage` in a port).

## Recommendations
- [Convention] Reference direction only inward; verify with architecture tests (see `architecture-tests.md`).
- [Convention] Infrastructure adapters are `internal sealed` where possible and exposed only through `Add<Layer>()`.
- [Team choice] Application may depend on EF Core's `DbSet<T>`/`IQueryable<T>` (not on providers). Reason: avoids a repository layer that re-implements LINQ. Domain still has no EF dependency.
- [Opinion] One Infrastructure project per service. Alternative: split `Infrastructure.Persistence` / `Infrastructure.Messaging` when teams or deployment units differ.

## Pitfalls
- [Convention] A "Shared"/"Common" project referenced by every layer becomes a dumping ground that breaks the dependency rule; keep shared kernels tiny and dependency-free.
- [Convention] Circular project references worked around with reflection or service location.

## Sources
- [Common web application architectures: Clean Architecture](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures#clean-architecture) — 2026-11-23
- [Dependency inversion (architectural principles)](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/architectural-principles#dependency-inversion) — 2026-11-23
- [Designing the infrastructure persistence layer](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design) — 2026-11-23
- [dotnet/eShop (Ordering.Domain / Ordering.Infrastructure / Ordering.API)](https://github.com/dotnet/eShop/tree/main/src) — 2026-11-23
