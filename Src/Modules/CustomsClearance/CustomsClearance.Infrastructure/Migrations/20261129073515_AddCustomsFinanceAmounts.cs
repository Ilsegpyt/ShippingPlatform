using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomsFinanceAmounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Egp",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Eur",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Usd",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_Egp",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "[Egp] IS NULL OR [Egp] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_Eur",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "[Eur] IS NULL OR [Eur] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_Usd",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "[Usd] IS NULL OR [Usd] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_Egp",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_Eur",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_Usd",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "Egp",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "Eur",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "Usd",
                schema: "customs",
                table: "CustomsFinanceRequests");
        }
    }
}
