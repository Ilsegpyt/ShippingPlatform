using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOceanImportFclSuggestion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FclDecidedAtUtc",
                schema: "customs",
                table: "OceanImportDetails",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FclDecidedByName",
                schema: "customs",
                table: "OceanImportDetails",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FclOperationId",
                schema: "customs",
                table: "OceanImportDetails",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FclSuggestedAtUtc",
                schema: "customs",
                table: "OceanImportDetails",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FclSuggestionStatus",
                schema: "customs",
                table: "OceanImportDetails",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "None");

            migrationBuilder.CreateIndex(
                name: "IX_OceanImportDetails_FclSuggestionStatus",
                schema: "customs",
                table: "OceanImportDetails",
                column: "FclSuggestionStatus");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanImportDetails_FclSuggestionStatus",
                schema: "customs",
                table: "OceanImportDetails",
                sql: "[FclSuggestionStatus] IN ('None', 'Pending', 'Approved', 'Dismissed')");

            // One-time backfill: open, active Ocean Import shipments already at the inspection-report
            // stage become Pending FCL suggestions (the stage trigger only runs on later saves).
            migrationBuilder.Sql(@"
UPDATE d
SET d.[FclSuggestionStatus] = N'Pending',
    d.[FclSuggestedAtUtc] = SYSUTCDATETIME()
FROM [customs].[OceanImportDetails] AS d
INNER JOIN [customs].[CustomsShipments] AS s ON s.[Id] = d.[ShipmentId]
WHERE s.[ReportType] = N'OceanImport'
  AND s.[Status] = N'Open'
  AND s.[IsDeleted] = 0
  AND d.[FclSuggestionStatus] = N'None'
  AND LTRIM(RTRIM(d.[CurrentStage])) = N'Inspection has been completed, and we are waiting for the inspection report to be Approved';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OceanImportDetails_FclSuggestionStatus",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanImportDetails_FclSuggestionStatus",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "FclDecidedAtUtc",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "FclDecidedByName",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "FclOperationId",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "FclSuggestedAtUtc",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "FclSuggestionStatus",
                schema: "customs",
                table: "OceanImportDetails");
        }
    }
}
