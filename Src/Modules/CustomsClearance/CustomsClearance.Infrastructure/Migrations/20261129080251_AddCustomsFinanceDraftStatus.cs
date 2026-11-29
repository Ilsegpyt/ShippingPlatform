using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomsFinanceDraftStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_Status",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_Status",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "[Status] IN ('Pending', 'Approved', 'Deferred', 'OnHold', 'Draft')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_Status",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_Status",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "[Status] IN ('Pending', 'Approved', 'Deferred', 'OnHold')");
        }
    }
}
