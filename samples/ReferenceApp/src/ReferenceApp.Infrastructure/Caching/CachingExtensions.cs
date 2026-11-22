using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace ReferenceApp.Infrastructure.Caching;

public static class CachingExtensions
{
    // <snippet:hybridcache-redis-setup>
    public static IServiceCollection AddCaching(this IServiceCollection services, IConfiguration configuration)
    {
        var redis = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redis))
        {
            // One multiplexer per process: it is thread-safe and expensive to create.
            services.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                var options = ConfigurationOptions.Parse(redis);
                options.AbortOnConnectFail = false;
                options.ConnectTimeout = 5_000;
                options.SyncTimeout = 2_000;
                return ConnectionMultiplexer.Connect(options);
            });

            // IDistributedCache over the same multiplexer becomes HybridCache's L2.
            services.AddStackExchangeRedisCache(o => o.InstanceName = "referenceapp:");
            services.AddOptions<RedisCacheOptions>()
                .Configure<IConnectionMultiplexer>((o, mux) => o.ConnectionMultiplexerFactory = () => Task.FromResult(mux));

            services.AddSingleton<RedisDistributedLock>();
            services.AddSingleton<RedisKeyScanner>();
        }

        services.AddHybridCache(o =>
        {
            o.MaximumPayloadBytes = 1024 * 1024;
            o.DefaultEntryOptions = new HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(5),
                LocalCacheExpiration = TimeSpan.FromMinutes(1),
            };
        });
        return services;
    }
    // </snippet:hybridcache-redis-setup>
}
