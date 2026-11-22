using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReferenceApp.Migrations.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderStatusIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // <snippet:efcore-migration-online-index>
            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status",
                table: "Orders",
                column: "Status")
                .Annotation("SqlServer:Online", true);
            // </snippet:efcore-migration-online-index>
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_Status",
                table: "Orders");
        }
    }
}
