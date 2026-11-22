using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ReferenceApp.Application.Abstractions;

namespace ReferenceApp.Infrastructure.Persistence;

public enum DatabaseProvider
{
    PostgreSql = 0,
    SqlServer = 1,
}

// <snippet:options-validate-on-start>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required]
    public DatabaseProvider Provider { get; set; } = DatabaseProvider.PostgreSql;

    [Required]
    public string ConnectionString { get; set; } = string.Empty;
}
// </snippet:options-validate-on-start>

public static class PersistenceExtensions
{
    public const string PostgreSqlMigrationsAssembly = "ReferenceApp.Migrations.PostgreSql";
    public const string SqlServerMigrationsAssembly = "ReferenceApp.Migrations.SqlServer";

    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        // <snippet:options-registration>
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        // </snippet:options-registration>

        var options = GetDatabaseOptions(configuration);
        services.AddDbContext<OrderingDbContext>(db => db.UseOrderingDatabase(options.Provider, options.ConnectionString));
        services.AddScoped<IOrderingDbContext>(sp => sp.GetRequiredService<OrderingDbContext>());
        return services;
    }

    public static DatabaseOptions GetDatabaseOptions(IConfiguration configuration) =>
        configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>() ?? new DatabaseOptions();

    // <snippet:efcore-provider-selection>
    public static DbContextOptionsBuilder UseOrderingDatabase(
        this DbContextOptionsBuilder builder, DatabaseProvider provider, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return provider switch
        {
            DatabaseProvider.PostgreSql => builder
                .UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.MigrationsAssembly(PostgreSqlMigrationsAssembly);
                    npgsql.EnableRetryOnFailure();
                })
                .UseSnakeCaseNamingConvention(),
            DatabaseProvider.SqlServer => builder
                .UseSqlServer(connectionString, sql =>
                {
                    sql.MigrationsAssembly(SqlServerMigrationsAssembly);
                    sql.EnableRetryOnFailure();
                }),
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported database provider."),
        };
    }
    // </snippet:efcore-provider-selection>
}
