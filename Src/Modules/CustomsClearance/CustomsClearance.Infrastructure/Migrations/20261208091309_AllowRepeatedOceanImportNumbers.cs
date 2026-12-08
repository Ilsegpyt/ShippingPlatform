using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AllowRepeatedOceanImportNumbers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_CustomsShipments_ReportType_CertificateNumber",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.DropIndex(
                name: "UX_CustomsShipments_ReportType_ShipmentNumber",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.CreateIndex(
                name: "UX_CustomsShipments_ReportType_CertificateNumber",
                schema: "customs",
                table: "CustomsShipments",
                columns: new[] { "ReportType", "CertificateNumber" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [ReportType] <> 'OceanImport' AND [CertificateNumber] IS NOT NULL AND [CertificateNumber] <> ''");

            migrationBuilder.CreateIndex(
                name: "UX_CustomsShipments_ReportType_ShipmentNumber",
                schema: "customs",
                table: "CustomsShipments",
                columns: new[] { "ReportType", "ShipmentNumber" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [ReportType] <> 'OceanImport' AND [ShipmentNumber] IS NOT NULL AND [ShipmentNumber] <> ''");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_CustomsShipments_ReportType_CertificateNumber",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.DropIndex(
                name: "UX_CustomsShipments_ReportType_ShipmentNumber",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.CreateIndex(
                name: "UX_CustomsShipments_ReportType_CertificateNumber",
                schema: "customs",
                table: "CustomsShipments",
                columns: new[] { "ReportType", "CertificateNumber" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [CertificateNumber] IS NOT NULL AND [CertificateNumber] <> ''");

            migrationBuilder.CreateIndex(
                name: "UX_CustomsShipments_ReportType_ShipmentNumber",
                schema: "customs",
                table: "CustomsShipments",
                columns: new[] { "ReportType", "ShipmentNumber" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [ShipmentNumber] IS NOT NULL AND [ShipmentNumber] <> ''");
        }
    }
}
