using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CustomsDetailsIsDeletedForReuse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_OceanImportDetails_AcidNumber",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropIndex(
                name: "UX_OceanImportDetails_Hbl",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropIndex(
                name: "UX_OceanImportDetails_Mbl",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropIndex(
                name: "UX_OceanExportDetails_BookingNumber",
                schema: "customs",
                table: "OceanExportDetails");

            migrationBuilder.DropIndex(
                name: "UX_OceanExportDetails_CommercialInvoiceNumber",
                schema: "customs",
                table: "OceanExportDetails");

            migrationBuilder.DropIndex(
                name: "UX_DomesticImportDetails_CommercialInvoiceNumber",
                schema: "customs",
                table: "DomesticImportDetails");

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "customs",
                table: "OceanImportDetails",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "customs",
                table: "OceanExportDetails",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "customs",
                table: "DomesticImportDetails",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // Backfill: details of shipments already in the Inactive archive are marked deleted,
            // so their numbers become reusable as soon as the new filtered indexes exist.
            migrationBuilder.Sql(@"
UPDATE d SET d.IsDeleted = 1 FROM customs.OceanImportDetails d
    INNER JOIN customs.CustomsShipments s ON s.Id = d.ShipmentId WHERE s.IsDeleted = 1;
UPDATE d SET d.IsDeleted = 1 FROM customs.OceanExportDetails d
    INNER JOIN customs.CustomsShipments s ON s.Id = d.ShipmentId WHERE s.IsDeleted = 1;
UPDATE d SET d.IsDeleted = 1 FROM customs.DomesticImportDetails d
    INNER JOIN customs.CustomsShipments s ON s.Id = d.ShipmentId WHERE s.IsDeleted = 1;");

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

            migrationBuilder.CreateIndex(
                name: "UX_OceanImportDetails_Mbl",
                schema: "customs",
                table: "OceanImportDetails",
                column: "Mbl",
                unique: true,
                filter: "[IsDeleted] = 0 AND [Mbl] IS NOT NULL AND [Mbl] <> ''");

            migrationBuilder.CreateIndex(
                name: "UX_OceanExportDetails_BookingNumber",
                schema: "customs",
                table: "OceanExportDetails",
                column: "BookingNumber",
                unique: true,
                filter: "[IsDeleted] = 0 AND [BookingNumber] IS NOT NULL AND [BookingNumber] <> ''");

            migrationBuilder.CreateIndex(
                name: "UX_OceanExportDetails_CommercialInvoiceNumber",
                schema: "customs",
                table: "OceanExportDetails",
                column: "CommercialInvoiceNumber",
                unique: true,
                filter: "[IsDeleted] = 0 AND [CommercialInvoiceNumber] IS NOT NULL AND [CommercialInvoiceNumber] <> ''");

            migrationBuilder.CreateIndex(
                name: "UX_DomesticImportDetails_CommercialInvoiceNumber",
                schema: "customs",
                table: "DomesticImportDetails",
                column: "CommercialInvoiceNumber",
                unique: true,
                filter: "[IsDeleted] = 0 AND [CommercialInvoiceNumber] IS NOT NULL AND [CommercialInvoiceNumber] <> ''");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_OceanImportDetails_AcidNumber",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropIndex(
                name: "UX_OceanImportDetails_Hbl",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropIndex(
                name: "UX_OceanImportDetails_Mbl",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropIndex(
                name: "UX_OceanExportDetails_BookingNumber",
                schema: "customs",
                table: "OceanExportDetails");

            migrationBuilder.DropIndex(
                name: "UX_OceanExportDetails_CommercialInvoiceNumber",
                schema: "customs",
                table: "OceanExportDetails");

            migrationBuilder.DropIndex(
                name: "UX_DomesticImportDetails_CommercialInvoiceNumber",
                schema: "customs",
                table: "DomesticImportDetails");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "customs",
                table: "OceanExportDetails");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "customs",
                table: "DomesticImportDetails");

            migrationBuilder.CreateIndex(
                name: "UX_OceanImportDetails_AcidNumber",
                schema: "customs",
                table: "OceanImportDetails",
                column: "AcidNumber",
                unique: true,
                filter: "[AcidNumber] IS NOT NULL AND [AcidNumber] <> ''");

            migrationBuilder.CreateIndex(
                name: "UX_OceanImportDetails_Hbl",
                schema: "customs",
                table: "OceanImportDetails",
                column: "Hbl",
                unique: true,
                filter: "[Hbl] IS NOT NULL AND [Hbl] <> ''");

            migrationBuilder.CreateIndex(
                name: "UX_OceanImportDetails_Mbl",
                schema: "customs",
                table: "OceanImportDetails",
                column: "Mbl",
                unique: true,
                filter: "[Mbl] IS NOT NULL AND [Mbl] <> ''");

            migrationBuilder.CreateIndex(
                name: "UX_OceanExportDetails_BookingNumber",
                schema: "customs",
                table: "OceanExportDetails",
                column: "BookingNumber",
                unique: true,
                filter: "[BookingNumber] IS NOT NULL AND [BookingNumber] <> ''");

            migrationBuilder.CreateIndex(
                name: "UX_OceanExportDetails_CommercialInvoiceNumber",
                schema: "customs",
                table: "OceanExportDetails",
                column: "CommercialInvoiceNumber",
                unique: true,
                filter: "[CommercialInvoiceNumber] IS NOT NULL AND [CommercialInvoiceNumber] <> ''");

            migrationBuilder.CreateIndex(
                name: "UX_DomesticImportDetails_CommercialInvoiceNumber",
                schema: "customs",
                table: "DomesticImportDetails",
                column: "CommercialInvoiceNumber",
                unique: true,
                filter: "[CommercialInvoiceNumber] IS NOT NULL AND [CommercialInvoiceNumber] <> ''");
        }
    }
}
