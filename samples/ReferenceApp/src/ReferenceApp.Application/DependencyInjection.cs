using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ReferenceApp.Application.Orders;

namespace ReferenceApp.Application;

// <snippet:di-add-layer>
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
// </snippet:di-add-layer>
