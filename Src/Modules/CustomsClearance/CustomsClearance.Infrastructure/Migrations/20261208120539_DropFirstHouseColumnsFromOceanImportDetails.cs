using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DropFirstHouseColumnsFromOceanImportDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // These columns only repeat the first house. Stops, with nothing dropped, if any shipment differs from it.
            // EXEC: an idempotent script must still compile once the columns are gone.
            migrationBuilder.Sql("""
                EXEC(N'
                IF EXISTS (
                    SELECT ShipmentId, AcidNumber, Hbl, CustomsDeclarations, Commodity, MissingDocs, Track, InspectionDate, CurrentStage
                    FROM customs.OceanImportDetails
                    EXCEPT
                    SELECT ShipmentId, AcidNumber, Hbl, CustomsDeclarations, Commodity, MissingDocs, Track, InspectionDate, CurrentStage
                    FROM customs.OceanImportHouses
                    WHERE Ordinal = 1)
                    THROW 50001, ''OceanImportDetails differs from the first house of at least one shipment.'', 1;');
                """);

            migrationBuilder.DropIndex(
                name: "UX_OceanImportDetails_AcidNumber",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropIndex(
                name: "UX_OceanImportDetails_Hbl",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanImportDetails_AcidNumber",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanImportDetails_Track",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "AcidNumber",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "Commodity",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "CurrentStage",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "CustomsDeclarations",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "Hbl",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "InspectionDate",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "MissingDocs",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "Track",
                schema: "customs",
                table: "OceanImportDetails");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AcidNumber",
                schema: "customs",
                table: "OceanImportDetails",
                type: "nvarchar(19)",
                maxLength: 19,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Commodity",
                schema: "customs",
                table: "OceanImportDetails",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CurrentStage",
                schema: "customs",
                table: "OceanImportDetails",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomsDeclarations",
                schema: "customs",
                table: "OceanImportDetails",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Hbl",
                schema: "customs",
                table: "OceanImportDetails",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "InspectionDate",
                schema: "customs",
                table: "OceanImportDetails",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MissingDocs",
                schema: "customs",
                table: "OceanImportDetails",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Track",
                schema: "customs",
                table: "OceanImportDetails",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.Sql("""
                EXEC(N'
                UPDATE d
                SET d.AcidNumber = h.AcidNumber,
                    d.Hbl = h.Hbl,
                    d.CustomsDeclarations = h.CustomsDeclarations,
                    d.Commodity = h.Commodity,
                    d.MissingDocs = h.MissingDocs,
                    d.Track = h.Track,
                    d.InspectionDate = h.InspectionDate,
                    d.CurrentStage = h.CurrentStage
                FROM customs.OceanImportDetails d
                JOIN customs.OceanImportHouses h ON h.ShipmentId = d.ShipmentId AND h.Ordinal = 1;');
                """);

            migrationBuilder.CreateIndex(
                name: "UX_OceanImportDetails_AcidNumber",
                schema: "customs",
                table: "OceanImportDetails",
                column: "AcidNumber",
                unique: true,
                filter: "[IsDeleted] = 0 AND [AcidNumber] IS NOT NULL AND [AcidNumber] <> ''");

            migrationBuilder.CreateIndex(
                name: "UX_OceanImportDetails_Hbl",
                schema: "customs",
                table: "OceanImportDetails",
                column: "Hbl",
                unique: true,
                filter: "[IsDeleted] = 0 AND [Hbl] IS NOT NULL AND [Hbl] <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanImportDetails_AcidNumber",
                schema: "customs",
                table: "OceanImportDetails",
                sql: "[AcidNumber] IS NULL OR (LEN([AcidNumber]) = 19 AND [AcidNumber] NOT LIKE '%[^0-9]%')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanImportDetails_Track",
                schema: "customs",
                table: "OceanImportDetails",
                sql: "[Track] IS NULL OR [Track] IN ('Blue', 'Yellow', 'Green', 'Red', 'GreenImports')");
        }
    }
}
