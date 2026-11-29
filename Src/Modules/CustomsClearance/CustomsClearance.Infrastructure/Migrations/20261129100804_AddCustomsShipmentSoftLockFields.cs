using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomsShipmentSoftLockFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LockedAtUtc",
                schema: "customs",
                table: "CustomsShipments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LockedByName",
                schema: "customs",
                table: "CustomsShipments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LockedByUserId",
                schema: "customs",
                table: "CustomsShipments",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LockedAtUtc",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.DropColumn(
                name: "LockedByName",
                schema: "customs",
                table: "CustomsShipments");

            migrationBuilder.DropColumn(
                name: "LockedByUserId",
                schema: "customs",
                table: "CustomsShipments");
        }
    }
}
