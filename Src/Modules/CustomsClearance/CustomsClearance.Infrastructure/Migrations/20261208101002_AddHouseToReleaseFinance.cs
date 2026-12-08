using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddHouseToReleaseFinance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_CustomsFinanceRequests_ShipmentId_Kind",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.AddColumn<Guid>(
                name: "HouseId",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "HouseId",
                schema: "customs",
                table: "CustomsFinanceApprovalBatchItems",
                type: "uniqueidentifier",
                nullable: true);

            // Existing Release requests and History rows belong to the shipment's first (until now only) house.
            migrationBuilder.Sql("""
                UPDATE r SET r.[HouseId] = h.[Id]
                FROM [customs].[CustomsFinanceRequests] r
                JOIN [customs].[OceanImportHouses] h ON h.[ShipmentId] = r.[ShipmentId] AND h.[Ordinal] = 1
                WHERE r.[Kind] = 'Release';
                """);

            migrationBuilder.Sql("""
                UPDATE i SET i.[HouseId] = h.[Id]
                FROM [customs].[CustomsFinanceApprovalBatchItems] i
                JOIN [customs].[CustomsFinanceApprovalBatches] b ON b.[Id] = i.[BatchId] AND b.[Kind] = 'Release'
                JOIN [customs].[OceanImportHouses] h ON h.[ShipmentId] = i.[ShipmentId] AND h.[Ordinal] = 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_CustomsFinanceRequests_HouseId",
                schema: "customs",
                table: "CustomsFinanceRequests",
                column: "HouseId");

            migrationBuilder.CreateIndex(
                name: "UX_CustomsFinanceRequests_ShipmentId_Kind_HouseId",
                schema: "customs",
                table: "CustomsFinanceRequests",
                columns: new[] { "ShipmentId", "Kind", "HouseId" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_HouseId",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "([Kind] = 'Arrival' AND [HouseId] IS NULL) OR ([Kind] = 'Release' AND [HouseId] IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_CustomsFinanceRequests_OceanImportHouses_HouseId",
                schema: "customs",
                table: "CustomsFinanceRequests",
                column: "HouseId",
                principalSchema: "customs",
                principalTable: "OceanImportHouses",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Fails on purpose (nothing is lost) once two houses of one shipment have their own Release request.
            migrationBuilder.DropForeignKey(
                name: "FK_CustomsFinanceRequests_OceanImportHouses_HouseId",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropIndex(
                name: "IX_CustomsFinanceRequests_HouseId",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropIndex(
                name: "UX_CustomsFinanceRequests_ShipmentId_Kind_HouseId",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_HouseId",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "HouseId",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "HouseId",
                schema: "customs",
                table: "CustomsFinanceApprovalBatchItems");

            migrationBuilder.CreateIndex(
                name: "UX_CustomsFinanceRequests_ShipmentId_Kind",
                schema: "customs",
                table: "CustomsFinanceRequests",
                columns: new[] { "ShipmentId", "Kind" },
                unique: true);
        }
    }
}
