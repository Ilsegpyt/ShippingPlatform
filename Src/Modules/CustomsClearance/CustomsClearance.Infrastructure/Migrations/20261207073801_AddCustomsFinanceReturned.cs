using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomsFinanceReturned : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ReturnedAtUtc",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnedByName",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReturnedAtUtc",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "ReturnedByName",
                schema: "customs",
                table: "CustomsFinanceRequests");
        }
    }
}
