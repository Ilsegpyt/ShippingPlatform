using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomsCloseAuditAndCostStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClosedByName",
                schema: "customs",
                table: "CustomsShipments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClosedByUserId",
                schema: "customs",
                table: "CustomsShipments",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CostReceivedAtUtc",
                schema: "customs",
                table: "CustomsShipments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CostReceivedByName",
                schema: "customs",
                table: "CustomsShipments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CostReceivedByUserId",
                schema: "customs",
                table: "CustomsShipments",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CostSentAtUtc",
                schema: "customs",
                table: "CustomsShipments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CostSentByName",
                schema: "customs",
                table: "CustomsShipments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CostSentByUserId",
                schema: "customs",
                table: "CustomsShipments",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClosedByName",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.DropColumn(
                name: "ClosedByUserId",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.DropColumn(
                name: "CostReceivedAtUtc",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.DropColumn(
                name: "CostReceivedByName",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.DropColumn(
                name: "CostReceivedByUserId",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.DropColumn(
                name: "CostSentAtUtc",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.DropColumn(
                name: "CostSentByName",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.DropColumn(
                name: "CostSentByUserId",
                schema: "customs",
                table: "CustomsShipments");
        }
    }
}
