using System.ComponentModel.DataAnnotations;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ReferenceApp.Application.Abstractions;
using ReferenceApp.Domain.Common;
using ReferenceApp.Infrastructure.Persistence;

namespace ReferenceApp.Infrastructure.Messaging;

public sealed class MessagingOptions
{
    public const string SectionName = "Messaging";

    [Required]
    public string RabbitMqUri { get; set; } = "amqp://localhost:5672/";

    /// <summary>Requires the rabbitmq_delayed_message_exchange plugin (or a transport with native scheduling).</summary>
    public bool UseDelayedRedelivery { get; set; }
}

// <snippet:masstransit-publisher>
internal sealed class MassTransitIntegrationEventPublisher(IPublishEndpoint publishEndpoint) : IIntegrationEventPublisher
{
    // With UseBusOutbox(), the scoped IPublishEndpoint writes to the OutboxMessage table of the
    // request's DbContext; the delivery service sends it only after SaveChangesAsync commits.
    public Task PublishAsync<T>(T message, CancellationToken cancellationToken)
        where T : class => publishEndpoint.Publish(message, cancellationToken);
}
// </snippet:masstransit-publisher>

public static class MessagingExtensions
{
    public static IServiceCollection AddMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MessagingOptions>()
            .Bind(configuration.GetSection(MessagingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var messaging = configuration.GetSection(MessagingOptions.SectionName).Get<MessagingOptions>() ?? new MessagingOptions();
        var database = PersistenceExtensions.GetDatabaseOptions(configuration);

        services.AddScoped<IIntegrationEventPublisher, MassTransitIntegrationEventPublisher>();

        // <snippet:masstransit-setup>
        services.AddMassTransit(x =>
        {
            x.SetKebabCaseEndpointNameFormatter();

            x.AddEntityFrameworkOutbox<OrderingDbContext>(o =>
            {
                if (database.Provider == DatabaseProvider.PostgreSql)
                {
                    o.UsePostgres();
                }
                else
                {
                    o.UseSqlServer();
                }

                o.UseBusOutbox(); // publishes from the API write path go through the outbox
                o.QueryDelay = TimeSpan.FromSeconds(1);
                o.DuplicateDetectionWindow = TimeSpan.FromMinutes(30);
            });

            x.AddConfigureEndpointsCallback((context, _, endpoint) =>
            {
                if (messaging.UseDelayedRedelivery)
                {
                    endpoint.UseDelayedRedelivery(r => r.Intervals(
                        TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15)));
                }

                endpoint.UseMessageRetry(r =>
                {
                    r.Exponential(5, TimeSpan.FromMilliseconds(200), TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(200));
                    r.Ignore<DomainException>(); // business rule failures will not succeed on retry
                });

                // Inbox (dedup by MessageId) + outbox for messages published by consumers.
                endpoint.UseEntityFrameworkOutbox<OrderingDbContext>(context);
            });

            x.AddConsumer<PaymentRequestedConsumer>();
            x.AddConsumer<PaymentCompletedConsumer>();
            x.AddSagaStateMachine<OrderStateMachine, OrderState>()
                .EntityFrameworkRepository(r =>
                {
                    r.ConcurrencyMode = ConcurrencyMode.Optimistic;
                    r.ExistingDbContext<OrderingDbContext>();
                    if (database.Provider == DatabaseProvider.PostgreSql)
                    {
                        r.UsePostgres();
                    }
                    else
                    {
                        r.UseSqlServer();
                    }
                });

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(new Uri(messaging.RabbitMqUri));
                cfg.ConfigureEndpoints(context);
            });
        });
        // </snippet:masstransit-setup>

        return services;
    }
}
