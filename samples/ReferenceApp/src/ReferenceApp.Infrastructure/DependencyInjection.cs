using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ReferenceApp.Infrastructure.Caching;
using ReferenceApp.Infrastructure.Http;
using ReferenceApp.Infrastructure.Idempotency;
using ReferenceApp.Infrastructure.Messaging;
using ReferenceApp.Infrastructure.Persistence;

namespace ReferenceApp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddPersistence(configuration)
            .AddCaching(configuration)
            .AddMessaging(configuration)
            .AddPaymentGateway();
        services.AddScoped<IdempotencyStore>();
        services.AddSingleton<IdempotencyCleanupService>();
        services.AddHostedService(sp => sp.GetRequiredService<IdempotencyCleanupService>());
        return services;
    }
}
