using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <summary>
    /// Customs Finance: multiple priced items per request.
    /// - New CustomsFinanceRequestItems (one row per item, own EGP / EUR / USD); every existing request is backfilled
    ///   into item Ordinal 1 (Arrival: "DTHC"; Release: its ItemName, or "Other" when it had amounts but no name).
    /// - CustomsFinanceExtraAmounts re-parented from FinanceRequestId to FinanceRequestItemId (unique per item).
    /// - CustomsFinanceRequests loses ItemName / Egp / Eur / Usd: shipment amounts are summed from the items.
    /// - New CustomsFinanceApprovalBatchItemLines (History snapshot per item); existing batch items are backfilled
    ///   into line Ordinal 1 and CustomsFinanceApprovalBatchItems.ItemName is dropped.
    /// Raw SQL is wrapped in EXEC so the idempotent init script still compiles once the legacy columns are gone.
    /// </summary>
    public partial class AddCustomsFinanceRequestItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---------- 1. New tables ----------
            migrationBuilder.CreateTable(
                name: "CustomsFinanceRequestItems",
                schema: "customs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FinanceRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ordinal = table.Column<int>(type: "int", nullable: false),
                    ItemName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Egp = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Eur = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Usd = table.Column<decimal>(type: "decimal(18,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomsFinanceRequestItems", x => x.Id);
                    table.CheckConstraint("CK_CustomsFinanceRequestItems_Egp", "[Egp] IS NULL OR [Egp] >= 0");
                    table.CheckConstraint("CK_CustomsFinanceRequestItems_Eur", "[Eur] IS NULL OR [Eur] >= 0");
                    table.CheckConstraint("CK_CustomsFinanceRequestItems_Ordinal", "[Ordinal] >= 1");
                    table.CheckConstraint("CK_CustomsFinanceRequestItems_Usd", "[Usd] IS NULL OR [Usd] >= 0");
                    table.ForeignKey(
                        name: "FK_CustomsFinanceRequestItems_CustomsFinanceRequests_FinanceRequestId",
                        column: x => x.FinanceRequestId,
                        principalSchema: "customs",
                        principalTable: "CustomsFinanceRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "UX_CustomsFinanceRequestItems_FinanceRequestId_Ordinal",
                schema: "customs",
                table: "CustomsFinanceRequestItems",
                columns: new[] { "FinanceRequestId", "Ordinal" },
                unique: true);

            migrationBuilder.CreateTable(
                name: "CustomsFinanceApprovalBatchItemLines",
                schema: "customs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BatchItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ordinal = table.Column<int>(type: "int", nullable: false),
                    ItemName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Egp = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Eur = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Usd = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ExtraAmountsJson = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomsFinanceApprovalBatchItemLines", x => x.Id);
                    table.CheckConstraint("CK_CustomsFinanceApprovalBatchItemLines_Ordinal", "[Ordinal] >= 1");
                    table.ForeignKey(
                        name: "FK_CustomsFinanceApprovalBatchItemLines_CustomsFinanceApprovalBatchItems_BatchItemId",
                        column: x => x.BatchItemId,
                        principalSchema: "customs",
                        principalTable: "CustomsFinanceApprovalBatchItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "UX_CustomsFinanceApprovalBatchItemLines_BatchItemId_Ordinal",
                schema: "customs",
                table: "CustomsFinanceApprovalBatchItemLines",
                columns: new[] { "BatchItemId", "Ordinal" },
                unique: true);

            // ---------- 2. Backfill request items (Ordinal 1) ----------
            // Every Arrival request gets its DTHC item. A Release request gets an item when it has anything to keep
            // (a name, an amount or an extra currency); a blank Release request simply has no items.
            migrationBuilder.Sql(@"
EXEC(N'
INSERT INTO [customs].[CustomsFinanceRequestItems] ([Id], [FinanceRequestId], [Ordinal], [ItemName], [Egp], [Eur], [Usd])
SELECT NEWID(), r.[Id], 1,
       CASE WHEN r.[Kind] = ''Arrival'' THEN ''DTHC''
            ELSE COALESCE(NULLIF(LTRIM(RTRIM(r.[ItemName])), ''''), ''Other'') END,
       r.[Egp], r.[Eur], r.[Usd]
FROM [customs].[CustomsFinanceRequests] r
WHERE r.[Kind] = ''Arrival''
   OR NULLIF(LTRIM(RTRIM(r.[ItemName])), '''') IS NOT NULL
   OR r.[Egp] IS NOT NULL OR r.[Eur] IS NOT NULL OR r.[Usd] IS NOT NULL
   OR EXISTS (SELECT 1 FROM [customs].[CustomsFinanceExtraAmounts] e WHERE e.[FinanceRequestId] = r.[Id]);
')");

            // ---------- 3. Re-parent extra amounts to the backfilled item ----------
            migrationBuilder.DropForeignKey(
                name: "FK_CustomsFinanceExtraAmounts_CustomsFinanceRequests_FinanceRequestId",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts");

            migrationBuilder.AddColumn<Guid>(
                name: "FinanceRequestItemId",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(@"
EXEC(N'
UPDATE e
SET e.[FinanceRequestItemId] = i.[Id]
FROM [customs].[CustomsFinanceExtraAmounts] e
INNER JOIN [customs].[CustomsFinanceRequestItems] i
    ON i.[FinanceRequestId] = e.[FinanceRequestId] AND i.[Ordinal] = 1;

-- Safety net: an extra whose request no longer exists cannot be kept (the FK cascade would have removed it anyway).
DELETE FROM [customs].[CustomsFinanceExtraAmounts] WHERE [FinanceRequestItemId] IS NULL;
')");

            migrationBuilder.DropIndex(
                name: "UX_CustomsFinanceExtraAmounts_FinanceRequestId_CurrencyCode",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts");

            migrationBuilder.DropColumn(
                name: "FinanceRequestId",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts");

            migrationBuilder.AlterColumn<Guid>(
                name: "FinanceRequestItemId",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_CustomsFinanceExtraAmounts_FinanceRequestItemId_CurrencyCode",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts",
                columns: new[] { "FinanceRequestItemId", "CurrencyCode" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CustomsFinanceExtraAmounts_CustomsFinanceRequestItems_FinanceRequestItemId",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts",
                column: "FinanceRequestItemId",
                principalSchema: "customs",
                principalTable: "CustomsFinanceRequestItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            // ---------- 4. Backfill History lines (Ordinal 1) from each batch item ----------
            migrationBuilder.Sql(@"
EXEC(N'
INSERT INTO [customs].[CustomsFinanceApprovalBatchItemLines] ([Id], [BatchItemId], [Ordinal], [ItemName], [Egp], [Eur], [Usd], [ExtraAmountsJson])
SELECT NEWID(), bi.[Id], 1,
       CASE WHEN b.[Kind] = ''Arrival'' THEN ''DTHC'' ELSE bi.[ItemName] END,
       bi.[Egp], bi.[Eur], bi.[Usd], bi.[ExtraAmountsJson]
FROM [customs].[CustomsFinanceApprovalBatchItems] bi
INNER JOIN [customs].[CustomsFinanceApprovalBatches] b ON b.[Id] = bi.[BatchId];
')");

            // ---------- 5. Drop the legacy header columns ----------
            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_Egp",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_Eur",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CustomsFinanceRequests_Usd",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "Egp",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "Eur",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "Usd",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "ItemName",
                schema: "customs",
                table: "CustomsFinanceRequests");

            migrationBuilder.DropColumn(
                name: "ItemName",
                schema: "customs",
                table: "CustomsFinanceApprovalBatchItems");
        }

        /// <inheritdoc />
        /// <remarks>
        /// Best effort, lossy for multi-item requests: the header gets the sums of its items and the first item's name;
        /// extras of the same currency across items are merged (summed) into one row per request.
        /// </remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // ---------- 1. Restore the legacy header columns ----------
            migrationBuilder.AddColumn<string>(
                name: "ItemName",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Egp",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Eur",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Usd",
                schema: "customs",
                table: "CustomsFinanceRequests",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ItemName",
                schema: "customs",
                table: "CustomsFinanceApprovalBatchItems",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.Sql(@"
EXEC(N'
UPDATE r
SET r.[Egp] = s.[Egp], r.[Eur] = s.[Eur], r.[Usd] = s.[Usd], r.[ItemName] = f.[ItemName]
FROM [customs].[CustomsFinanceRequests] r
INNER JOIN (
    SELECT [FinanceRequestId], SUM([Egp]) AS [Egp], SUM([Eur]) AS [Eur], SUM([Usd]) AS [Usd], MIN([Ordinal]) AS [FirstOrdinal]
    FROM [customs].[CustomsFinanceRequestItems]
    GROUP BY [FinanceRequestId]
) s ON s.[FinanceRequestId] = r.[Id]
INNER JOIN [customs].[CustomsFinanceRequestItems] f
    ON f.[FinanceRequestId] = r.[Id] AND f.[Ordinal] = s.[FirstOrdinal];

UPDATE bi
SET bi.[ItemName] = l.[ItemName]
FROM [customs].[CustomsFinanceApprovalBatchItems] bi
INNER JOIN [customs].[CustomsFinanceApprovalBatchItemLines] l
    ON l.[BatchItemId] = bi.[Id]
   AND l.[Ordinal] = (SELECT MIN(x.[Ordinal]) FROM [customs].[CustomsFinanceApprovalBatchItemLines] x WHERE x.[BatchItemId] = bi.[Id]);
')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_Egp",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "[Egp] IS NULL OR [Egp] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_Eur",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "[Eur] IS NULL OR [Eur] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CustomsFinanceRequests_Usd",
                schema: "customs",
                table: "CustomsFinanceRequests",
                sql: "[Usd] IS NULL OR [Usd] >= 0");

            // ---------- 2. Re-parent extras back to the request (merge same currency across items) ----------
            migrationBuilder.DropForeignKey(
                name: "FK_CustomsFinanceExtraAmounts_CustomsFinanceRequestItems_FinanceRequestItemId",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts");

            migrationBuilder.DropIndex(
                name: "UX_CustomsFinanceExtraAmounts_FinanceRequestItemId_CurrencyCode",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts");

            migrationBuilder.AddColumn<Guid>(
                name: "FinanceRequestId",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(@"
EXEC(N'
UPDATE e
SET e.[FinanceRequestId] = i.[FinanceRequestId]
FROM [customs].[CustomsFinanceExtraAmounts] e
INNER JOIN [customs].[CustomsFinanceRequestItems] i ON i.[Id] = e.[FinanceRequestItemId];

UPDATE e
SET e.[Amount] = t.[Total]
FROM [customs].[CustomsFinanceExtraAmounts] e
INNER JOIN (
    SELECT [FinanceRequestId], [CurrencyCode], SUM([Amount]) AS [Total]
    FROM [customs].[CustomsFinanceExtraAmounts]
    GROUP BY [FinanceRequestId], [CurrencyCode]
) t ON t.[FinanceRequestId] = e.[FinanceRequestId] AND t.[CurrencyCode] = e.[CurrencyCode];

WITH d AS (
    SELECT ROW_NUMBER() OVER (PARTITION BY [FinanceRequestId], [CurrencyCode] ORDER BY [Id]) AS [Rn]
    FROM [customs].[CustomsFinanceExtraAmounts]
)
DELETE FROM d WHERE [Rn] > 1;
')");

            migrationBuilder.DropColumn(
                name: "FinanceRequestItemId",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts");

            migrationBuilder.AlterColumn<Guid>(
                name: "FinanceRequestId",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_CustomsFinanceExtraAmounts_FinanceRequestId_CurrencyCode",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts",
                columns: new[] { "FinanceRequestId", "CurrencyCode" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CustomsFinanceExtraAmounts_CustomsFinanceRequests_FinanceRequestId",
                schema: "customs",
                table: "CustomsFinanceExtraAmounts",
                column: "FinanceRequestId",
                principalSchema: "customs",
                principalTable: "CustomsFinanceRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            // ---------- 3. Drop the new tables ----------
            migrationBuilder.DropTable(
                name: "CustomsFinanceApprovalBatchItemLines",
                schema: "customs");

            migrationBuilder.DropTable(
                name: "CustomsFinanceRequestItems",
                schema: "customs");
        }
    }
}
