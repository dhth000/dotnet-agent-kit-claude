using MassTransit;
using Microsoft.EntityFrameworkCore;
using ReferenceApp.Application.Abstractions;
using ReferenceApp.Domain.Orders;
using ReferenceApp.Infrastructure.Idempotency;
using ReferenceApp.Infrastructure.Messaging;
using ReferenceApp.Infrastructure.Persistence.Configurations;

namespace ReferenceApp.Infrastructure.Persistence;

// <snippet:efcore-dbcontext>
public sealed class OrderingDbContext(DbContextOptions<OrderingDbContext> options)
    : DbContext(options), IOrderingDbContext
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var provider = Database.IsNpgsql() ? DatabaseProvider.PostgreSql : DatabaseProvider.SqlServer;

        // One IEntityTypeConfiguration<T> per entity; no attributes on domain types.
        modelBuilder.ApplyConfiguration(new OrderConfiguration(provider));
        modelBuilder.ApplyConfiguration(new OrderLineConfiguration());
        modelBuilder.ApplyConfiguration(new IdempotencyRecordConfiguration());
        new OrderStateMap(provider).Configure(modelBuilder);

        // MassTransit transactional outbox + inbox tables live in the same database/transaction.
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}
// </snippet:efcore-dbcontext>
