using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using ReferenceApp.Infrastructure.Persistence;

namespace ReferenceApp.Migrations.SqlServer;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<OrderingDbContext>
{
    public OrderingDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("REFERENCEAPP_MIGRATIONS_CONNECTION")
            ?? "Server=localhost;Database=referenceapp;Integrated Security=true";
        var builder = new DbContextOptionsBuilder<OrderingDbContext>();
        builder.UseOrderingDatabase(DatabaseProvider.SqlServer, connectionString);
        return new OrderingDbContext(builder.Options);
    }
}
