using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveCustomsFinanceOnHold : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_Status",
                schema: "customs",
                table: "CustomsFinanceRequests");

            // On Hold was removed: on-hold requests go back to the request list as Pending (same as Restore).
            migrationBuilder.Sql(
                "UPDATE [customs].[CustomsFinanceRequests] " +
                "SET [Status] = 'Pending', [DeferredUntilDate] = NULL, [Note] = NULL, [UpdatedAtUtc] = SYSUTCDATETIME() " +
                "WHERE [Status] = 'OnHold';");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_Status",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "[Status] IN ('Pending', 'Approved', 'Deferred', 'Draft', 'Disbursed')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data is not restored: rows moved from OnHold to Pending stay Pending.
            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_Status",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_Status",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "[Status] IN ('Pending', 'Approved', 'Deferred', 'OnHold', 'Draft', 'Disbursed')");
        }
    }
}
