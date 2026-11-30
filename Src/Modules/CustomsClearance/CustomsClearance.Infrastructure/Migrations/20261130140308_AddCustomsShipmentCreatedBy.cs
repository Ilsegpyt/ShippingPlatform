using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomsShipmentCreatedBy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CreatedByName",
                schema: "customs",
                table: "CustomsShipments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreatedByUserId",
                schema: "customs",
                table: "CustomsShipments",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomsShipments_IsDeleted_ReportType_Status_CreatedByUserId",
                schema: "customs",
                table: "CustomsShipments",
                columns: new[] { "IsDeleted", "ReportType", "Status", "CreatedByUserId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CustomsShipments_IsDeleted_ReportType_Status_CreatedByUserId",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.DropColumn(
                name: "CreatedByName",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                schema: "customs",
                table: "CustomsShipments");
        }
    }
}
