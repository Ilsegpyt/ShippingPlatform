using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateCustomsClearanceAndCertificationTypes : Migration
    {
        private const string ClearanceTypesSql =
            "('Final', 'Transit', 'Drawback', 'TemporaryAdmission', 'Personal', 'Exemptions', 'CustomsSuspense', 'RepairAndReturn', 'DisplayAndReturn')";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Drop the old constraints first so no backfill step can violate them.
            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanImportDetails_ClearanceType",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanExportDetails_ClearanceType",
                schema: "customs",
                table: "OceanExportDetails");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanExportDetails_CustomsArea",
                schema: "customs",
                table: "OceanExportDetails");

            // 2. Ocean Import: widen ClearanceType, map legacy 'Import' -> 'Final', recreate the constraint.
            migrationBuilder.AlterColumn<string>(
                name: "ClearanceType",
                schema: "customs",
                table: "OceanImportDetails",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.Sql(
                "UPDATE [customs].[OceanImportDetails] SET [ClearanceType] = 'Final' WHERE [ClearanceType] = 'Import';");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanImportDetails_ClearanceType",
                schema: "customs",
                table: "OceanImportDetails",
                sql: "[ClearanceType] IN " + ClearanceTypesSql);

            // 3. Ocean Export: ClearanceType (Certificate/Bosla) becomes CertificationType, values preserved.
            migrationBuilder.RenameColumn(
                name: "ClearanceType",
                schema: "customs",
                table: "OceanExportDetails",
                newName: "CertificationType");

            // New ClearanceType; the 'Final' default backfills every existing row.
            migrationBuilder.AddColumn<string>(
                name: "ClearanceType",
                schema: "customs",
                table: "OceanExportDetails",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Final");

            // Drop the backfill default so the column matches the model (value is always sent on create).
            migrationBuilder.AlterColumn<string>(
                name: "ClearanceType",
                schema: "customs",
                table: "OceanExportDetails",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(40)",
                oldMaxLength: 40,
                oldDefaultValue: "Final");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanExportDetails_CertificationType",
                schema: "customs",
                table: "OceanExportDetails",
                sql: "[CertificationType] IN ('Certificate', 'Bosla')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanExportDetails_ClearanceType",
                schema: "customs",
                table: "OceanExportDetails",
                sql: "[ClearanceType] IN " + ClearanceTypesSql);

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanExportDetails_CustomsArea",
                schema: "customs",
                table: "OceanExportDetails",
                sql: "[CertificationType] = 'Bosla' OR ([CertificationType] = 'Certificate' AND ([CustomsArea] IS NULL OR [CustomsArea] = ''))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanImportDetails_ClearanceType",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanExportDetails_CertificationType",
                schema: "customs",
                table: "OceanExportDetails");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanExportDetails_ClearanceType",
                schema: "customs",
                table: "OceanExportDetails");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanExportDetails_CustomsArea",
                schema: "customs",
                table: "OceanExportDetails");

            // Ocean Import: only Import/Transit existed before; every non-Transit regime maps back to Import.
            migrationBuilder.Sql(
                "UPDATE [customs].[OceanImportDetails] SET [ClearanceType] = 'Import' WHERE [ClearanceType] <> 'Transit';");

            migrationBuilder.AlterColumn<string>(
                name: "ClearanceType",
                schema: "customs",
                table: "OceanImportDetails",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(40)",
                oldMaxLength: 40);

            // Ocean Export: drop the new ClearanceType and rename CertificationType back.
            migrationBuilder.DropColumn(
                name: "ClearanceType",
                schema: "customs",
                table: "OceanExportDetails");

            migrationBuilder.RenameColumn(
                name: "CertificationType",
                schema: "customs",
                table: "OceanExportDetails",
                newName: "ClearanceType");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanImportDetails_ClearanceType",
                schema: "customs",
                table: "OceanImportDetails",
                sql: "[ClearanceType] IN ('Import', 'Transit')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanExportDetails_ClearanceType",
                schema: "customs",
                table: "OceanExportDetails",
                sql: "[ClearanceType] IN ('Certificate', 'Bosla')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanExportDetails_CustomsArea",
                schema: "customs",
                table: "OceanExportDetails",
                sql: "[ClearanceType] = 'Bosla' OR ([ClearanceType] = 'Certificate' AND ([CustomsArea] IS NULL OR [CustomsArea] = ''))");
        }
    }
}
