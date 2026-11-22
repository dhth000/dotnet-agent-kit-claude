using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using ReferenceApp.Infrastructure.Persistence;

namespace ReferenceApp.Migrations.PostgreSql;

// <snippet:efcore-design-time-factory>
/// <summary>
/// Used by `dotnet ef` (migrations add / script / bundle). No secrets here: the real connection string is
/// passed at apply time (bundle --connection, or the REFERENCEAPP_MIGRATIONS_CONNECTION variable).
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<OrderingDbContext>
{
    public OrderingDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("REFERENCEAPP_MIGRATIONS_CONNECTION")
            ?? "Host=localhost;Database=referenceapp";
        var builder = new DbContextOptionsBuilder<OrderingDbContext>();
        builder.UseOrderingDatabase(DatabaseProvider.PostgreSql, connectionString);
        return new OrderingDbContext(builder.Options);
    }
}
// </snippet:efcore-design-time-factory>
