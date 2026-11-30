using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenameTemporaryAdmissionClearanceType : Migration
    {
        private const string ClearanceTypesSql =
            "('Final', 'Transit', 'Drawback', 'Temporary', 'Personal', 'Exemptions', 'CustomsSuspense', 'RepairAndReturn', 'DisplayAndReturn')";

        private const string LegacyClearanceTypesSql =
            "('Final', 'Transit', 'Drawback', 'TemporaryAdmission', 'Personal', 'Exemptions', 'CustomsSuspense', 'RepairAndReturn', 'DisplayAndReturn')";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Drop the old constraints first so the backfill cannot violate them.
            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanImportDetails_ClearanceType",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanExportDetails_ClearanceType",
                schema: "customs",
                table: "OceanExportDetails");

            // 2. Backfill existing rows: 'TemporaryAdmission' -> 'Temporary'.
            migrationBuilder.Sql(
                "UPDATE [customs].[OceanImportDetails] SET [ClearanceType] = 'Temporary' WHERE [ClearanceType] = 'TemporaryAdmission';");

            migrationBuilder.Sql(
                "UPDATE [customs].[OceanExportDetails] SET [ClearanceType] = 'Temporary' WHERE [ClearanceType] = 'TemporaryAdmission';");

            // 3. Recreate the constraints with the new value.
            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanImportDetails_ClearanceType",
                schema: "customs",
                table: "OceanImportDetails",
                sql: "[ClearanceType] IN " + ClearanceTypesSql);

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanExportDetails_ClearanceType",
                schema: "customs",
                table: "OceanExportDetails",
                sql: "[ClearanceType] IN " + ClearanceTypesSql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanImportDetails_ClearanceType",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanExportDetails_ClearanceType",
                schema: "customs",
                table: "OceanExportDetails");

            migrationBuilder.Sql(
                "UPDATE [customs].[OceanImportDetails] SET [ClearanceType] = 'TemporaryAdmission' WHERE [ClearanceType] = 'Temporary';");

            migrationBuilder.Sql(
                "UPDATE [customs].[OceanExportDetails] SET [ClearanceType] = 'TemporaryAdmission' WHERE [ClearanceType] = 'Temporary';");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanImportDetails_ClearanceType",
                schema: "customs",
                table: "OceanImportDetails",
                sql: "[ClearanceType] IN " + LegacyClearanceTypesSql);

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanExportDetails_ClearanceType",
                schema: "customs",
                table: "OceanExportDetails",
                sql: "[ClearanceType] IN " + LegacyClearanceTypesSql);
        }
    }
}
