using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReferenceApp.Domain.Orders;

namespace ReferenceApp.Infrastructure.Persistence.Configurations;

// <snippet:efcore-entity-configuration>
internal sealed class OrderConfiguration(DatabaseProvider provider) : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(32);

        // Money is a value object mapped as a complex type: columns live on the Orders table.
        builder.ComplexProperty(o => o.Total, money =>
        {
            money.Property(m => m.Amount).HasPrecision(18, 2);
            money.Property(m => m.Currency).HasMaxLength(3);
        });

        builder.HasMany(o => o.Lines).WithOne().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(o => o.DomainEvents);

        builder.HasIndex(o => o.CustomerId);
        builder.HasIndex(o => new { o.PlacedAt, o.Id }); // supports keyset pagination

        // SQL Server: ONLINE = ON (Enterprise/Developer/Azure SQL). PostgreSQL: see the hand-edited
        // AddOrderStatusIndex migration (CREATE INDEX CONCURRENTLY outside a transaction).
        builder.HasIndex(o => o.Status).IsCreatedOnline();

        ConfigureConcurrencyToken(builder);
    }
    // </snippet:efcore-entity-configuration>

    // <snippet:efcore-concurrency-token>
    private void ConfigureConcurrencyToken(EntityTypeBuilder<Order> builder)
    {
        if (provider == DatabaseProvider.PostgreSql)
        {
            // PostgreSQL: map a uint row version to the xmin system column (no real column is created).
            builder.Property<uint>("Version").IsRowVersion().HasColumnName("xmin");
        }
        else
        {
            // SQL Server: rowversion column, updated by the server on every write.
            builder.Property<byte[]>("Version").IsRowVersion();
        }
    }
    // </snippet:efcore-concurrency-token>
}

internal sealed class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();
        builder.Property(l => l.Sku).HasMaxLength(64);
        builder.ComplexProperty(l => l.UnitPrice, money =>
        {
            money.Property(m => m.Amount).HasPrecision(18, 2);
            money.Property(m => m.Currency).HasMaxLength(3);
        });
        builder.Ignore(l => l.LineTotal);
    }
}
