using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpgradeCustomsFinanceArrivalRelease : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_CustomsFinanceRequests",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropIndex(
                name: "IX_CustomsFinanceRequests_Status_DeferredUntilDate",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_Status",
                schema: "customs",
                table: "CustomsFinanceRequests");

            // Id and Kind are added nullable, backfilled for existing rows (each row gets its own NEWID(),
            // every existing request becomes an Arrival request), then made NOT NULL before the new PK and
            // the (ShipmentId, Kind) unique index are created. No column default is left behind.
            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ItemName",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kind",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE [customs].[CustomsFinanceRequests]
                SET [Id] = NEWID()
                WHERE [Id] IS NULL;

                UPDATE [customs].[CustomsFinanceRequests]
                SET [Kind] = N'Arrival'
                WHERE [Kind] IS NULL OR [Kind] = N'';

                UPDATE [customs].[CustomsFinanceRequests]
                SET [ItemName] = N'DTHC'
                WHERE [ItemName] IS NULL;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Kind",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_CustomsFinanceRequests",
                schema: "customs",
                table: "CustomsFinanceRequests",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "CustomsFinanceApprovalBatches",
                schema: "customs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ApprovedByUserId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ApprovedByName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ShipmentCount = table.Column<int>(type: "int", nullable: false),
                    TotalEgp = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TotalEur = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TotalUsd = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ExtraTotalsJson = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomsFinanceApprovalBatches", x => x.Id);
                    table.CheckConstraint("CK_CustomsFinanceApprovalBatches_Kind", "[Kind] IN ('Arrival', 'Release')");
                });

            migrationBuilder.CreateTable(
                name: "CustomsFinanceExtraAmounts",
                schema: "customs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FinanceRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomsFinanceExtraAmounts", x => x.Id);
                    table.CheckConstraint("CK_CustomsFinanceExtraAmounts_Amount", "[Amount] >= 0");
                    table.ForeignKey(
                        name: "FK_CustomsFinanceExtraAmounts_CustomsFinanceRequests_FinanceRequestId",
                        column: x => x.FinanceRequestId,
                        principalSchema: "customs",
                        principalTable: "CustomsFinanceRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomsFinanceApprovalBatchItems",
                schema: "customs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ShipmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ShipmentNumber = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ClientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Mbl = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ShippingLine = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ItemName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReferenceDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Egp = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Eur = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Usd = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ExtraAmountsJson = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomsFinanceApprovalBatchItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomsFinanceApprovalBatchItems_CustomsFinanceApprovalBatches_BatchId",
                        column: x => x.BatchId,
                        principalSchema: "customs",
                        principalTable: "CustomsFinanceApprovalBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomsFinanceRequests_Kind_Status_DeferredUntilDate",
                schema: "customs",
                table: "CustomsFinanceRequests",
                columns: new[] { "Kind", "Status", "DeferredUntilDate" });

            migrationBuilder.CreateIndex(
                name: "UX_CustomsFinanceRequests_ShipmentId_Kind",
                schema: "customs",
                table: "CustomsFinanceRequests",
                columns: new[] { "ShipmentId", "Kind" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_Kind",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "[Kind] IN ('Arrival', 'Release')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_Status",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "[Status] IN ('Pending', 'Approved', 'Deferred', 'OnHold', 'Draft', 'Disbursed')");

            migrationBuilder.CreateIndex(
                name: "IX_CustomsFinanceApprovalBatches_Kind_ApprovedAtUtc",
                schema: "customs",
                table: "CustomsFinanceApprovalBatches",
                columns: new[] { "Kind", "ApprovedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_CustomsFinanceApprovalBatches_ReferenceNumber",
                schema: "customs",
                table: "CustomsFinanceApprovalBatches",
                column: "ReferenceNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomsFinanceApprovalBatchItems_BatchId",
                schema: "customs",
                table: "CustomsFinanceApprovalBatchItems",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomsFinanceApprovalBatchItems_ShipmentId",
                schema: "customs",
                table: "CustomsFinanceApprovalBatchItems",
                column: "ShipmentId");

            migrationBuilder.CreateIndex(
                name: "UX_CustomsFinanceExtraAmounts_FinanceRequestId_CurrencyCode",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts",
                columns: new[] { "FinanceRequestId", "CurrencyCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomsFinanceApprovalBatchItems",
                schema: "customs");

            migrationBuilder.DropTable(
                name: "CustomsFinanceExtraAmounts",
                schema: "customs");

            migrationBuilder.DropTable(
                name: "CustomsFinanceApprovalBatches",
                schema: "customs");

            // Rollback to the 1:1 (ShipmentId PK) shape: only Arrival rows can survive, and Disbursed did not exist.
            migrationBuilder.Sql(
                """
                DELETE FROM [customs].[CustomsFinanceRequests] WHERE [Kind] <> N'Arrival';

                UPDATE [customs].[CustomsFinanceRequests]
                SET [Status] = N'Approved'
                WHERE [Status] = N'Disbursed';
                """);

            migrationBuilder.DropPrimaryKey(
                name: "PK_CustomsFinanceRequests",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropIndex(
                name: "IX_CustomsFinanceRequests_Kind_Status_DeferredUntilDate",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropIndex(
                name: "UX_CustomsFinanceRequests_ShipmentId_Kind",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_Kind",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_Status",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "Id",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "ItemName",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "Kind",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CustomsFinanceRequests",
                schema: "customs",
                table: "CustomsFinanceRequests",
                column: "ShipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomsFinanceRequests_Status_DeferredUntilDate",
                schema: "customs",
                table: "CustomsFinanceRequests",
                columns: new[] { "Status", "DeferredUntilDate" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_Status",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "[Status] IN ('Pending', 'Approved', 'Deferred', 'OnHold', 'Draft')");
        }
    }
}
