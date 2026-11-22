using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReferenceApp.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderStatusIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // <snippet:efcore-migration-concurrent-index>
            // CONCURRENTLY avoids locking writes on a large table, but cannot run inside a transaction.
            migrationBuilder.Sql(
                "CREATE INDEX CONCURRENTLY IF NOT EXISTS ix_orders_status ON orders (status);",
                suppressTransaction: true);
            // </snippet:efcore-migration-concurrent-index>
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "DROP INDEX CONCURRENTLY IF EXISTS ix_orders_status;",
                suppressTransaction: true);
        }
    }
}
