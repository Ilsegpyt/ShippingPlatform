using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomsClearance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOceanImportHousesAndSupplementary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ShipmentType",
                schema: "customs",
                table: "OceanImportDetails",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StorageFreeTime",
                schema: "customs",
                table: "OceanImportDetails",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "HouseId",
                schema: "customs",
                table: "CustomsUpdateLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "OceanImportHouses",
                schema: "customs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ShipmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Ordinal = table.Column<short>(type: "smallint", nullable: false),
                    ClientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FactoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AcidNumber = table.Column<string>(type: "nvarchar(19)", maxLength: 19, nullable: true),
                    CertificateNumber = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Track = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CustomsDeclarations = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Hbl = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Commodity = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MissingDocs = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    InspectionDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CurrentStage = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    LatestUpdate = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OceanImportHouses", x => x.Id);
                    table.CheckConstraint("CK_OceanImportHouses_AcidNumber", "[AcidNumber] IS NULL OR (LEN([AcidNumber]) = 19 AND [AcidNumber] NOT LIKE '%[^0-9]%')");
                    table.CheckConstraint("CK_OceanImportHouses_Ordinal", "[Ordinal] >= 1");
                    table.CheckConstraint("CK_OceanImportHouses_Track", "[Track] IS NULL OR [Track] IN ('Blue', 'Yellow', 'Green', 'Red', 'GreenImports')");
                    table.ForeignKey(
                        name: "FK_OceanImportHouses_CustomsClientFactories_FactoryId",
                        column: x => x.FactoryId,
                        principalSchema: "customs",
                        principalTable: "CustomsClientFactories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OceanImportHouses_CustomsShipments_ShipmentId",
                        column: x => x.ShipmentId,
                        principalSchema: "customs",
                        principalTable: "CustomsShipments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OceanImportSupplementary",
                schema: "customs",
                columns: table => new
                {
                    ShipmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Incoterms = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Pol = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CustomsStartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CustomsReleasedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DeliverToFactoryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DthcPaidDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OceanImportSupplementary", x => x.ShipmentId);
                    table.ForeignKey(
                        name: "FK_OceanImportSupplementary_CustomsShipments_ShipmentId",
                        column: x => x.ShipmentId,
                        principalSchema: "customs",
                        principalTable: "CustomsShipments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OceanImportDocsUpdates",
                schema: "customs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateText = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OceanImportDocsUpdates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OceanImportDocsUpdates_OceanImportHouses_HouseId",
                        column: x => x.HouseId,
                        principalSchema: "customs",
                        principalTable: "OceanImportHouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OceanImportHouseSupplementary",
                schema: "customs",
                columns: table => new
                {
                    HouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Shipper = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Invoice = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CiValueUsd = table.Column<decimal>(type: "decimal(15,2)", precision: 15, scale: 2, nullable: true),
                    ReceivedDocs = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ReceivedForm4Date = table.Column<DateOnly>(type: "date", nullable: true),
                    UnreceivedDocs = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OceanImportHouseSupplementary", x => x.HouseId);
                    table.CheckConstraint("CK_OceanImportHouseSupplementary_CiValueUsd", "[CiValueUsd] IS NULL OR [CiValueUsd] >= 0");
                    table.ForeignKey(
                        name: "FK_OceanImportHouseSupplementary_OceanImportHouses_HouseId",
                        column: x => x.HouseId,
                        principalSchema: "customs",
                        principalTable: "OceanImportHouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanImportDetails_ShipmentType",
                schema: "customs",
                table: "OceanImportDetails",
                sql: "[ShipmentType] IS NULL OR [ShipmentType] IN ('BackToBack', 'Direct', 'Consolidation', 'Lcl')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OceanImportDetails_StorageFreeTime",
                schema: "customs",
                table: "OceanImportDetails",
                sql: "[StorageFreeTime] IS NULL OR [StorageFreeTime] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_CustomsUpdateLogs_HouseId",
                schema: "customs",
                table: "CustomsUpdateLogs",
                column: "HouseId");

            migrationBuilder.CreateIndex(
                name: "IX_OceanImportDocsUpdates_HouseId_UpdatedAtUtc",
                schema: "customs",
                table: "OceanImportDocsUpdates",
                columns: new[] { "HouseId", "UpdatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_OceanImportHouses_CertificateNumber",
                schema: "customs",
                table: "OceanImportHouses",
                column: "CertificateNumber");

            migrationBuilder.CreateIndex(
                name: "IX_OceanImportHouses_ClientId",
                schema: "customs",
                table: "OceanImportHouses",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_OceanImportHouses_FactoryId",
                schema: "customs",
                table: "OceanImportHouses",
                column: "FactoryId");

            migrationBuilder.CreateIndex(
                name: "IX_OceanImportHouses_ShipmentId_Ordinal",
                schema: "customs",
                table: "OceanImportHouses",
                columns: new[] { "ShipmentId", "Ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_OceanImportHouses_AcidNumber",
                schema: "customs",
                table: "OceanImportHouses",
                column: "AcidNumber",
                unique: true,
                filter: "[IsDeleted] = 0 AND [AcidNumber] IS NOT NULL AND [AcidNumber] <> ''");

            migrationBuilder.CreateIndex(
                name: "UX_OceanImportHouses_Hbl",
                schema: "customs",
                table: "OceanImportHouses",
                column: "Hbl",
                unique: true,
                filter: "[IsDeleted] = 0 AND [Hbl] IS NOT NULL AND [Hbl] <> ''");

            migrationBuilder.AddForeignKey(
                name: "FK_CustomsUpdateLogs_OceanImportHouses_HouseId",
                schema: "customs",
                table: "CustomsUpdateLogs",
                column: "HouseId",
                principalSchema: "customs",
                principalTable: "OceanImportHouses",
                principalColumn: "Id");

            // Every existing Ocean Import shipment (Inactive ones too) gets one house, copied from its own columns,
            // with the shipment's id as house id. Its type stays null: nobody recorded it. The old columns are kept.
            // EXEC: the script must still compile after a later migration drops those columns.
            migrationBuilder.Sql(
                """
                EXEC(N'
                INSERT INTO [customs].[OceanImportHouses]
                    ([Id], [ShipmentId], [IsDeleted], [Ordinal], [ClientId], [FactoryId], [AcidNumber], [CertificateNumber],
                     [Track], [CustomsDeclarations], [Hbl], [Commodity], [MissingDocs], [InspectionDate], [CurrentStage], [LatestUpdate])
                SELECT
                    s.[Id], s.[Id], s.[IsDeleted], 1, s.[ClientId], NULL, d.[AcidNumber], s.[CertificateNumber],
                    d.[Track], d.[CustomsDeclarations], d.[Hbl], d.[Commodity], d.[MissingDocs], d.[InspectionDate], d.[CurrentStage], s.[LatestUpdate]
                FROM [customs].[CustomsShipments] s
                INNER JOIN [customs].[OceanImportDetails] d ON d.[ShipmentId] = s.[Id]
                WHERE s.[ReportType] = N''OceanImport'';

                UPDATE l
                SET l.[HouseId] = h.[Id]
                FROM [customs].[CustomsUpdateLogs] l
                INNER JOIN [customs].[OceanImportHouses] h ON h.[ShipmentId] = l.[ShipmentId];
                ');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CustomsUpdateLogs_OceanImportHouses_HouseId",
                schema: "customs",
                table: "CustomsUpdateLogs");

            migrationBuilder.DropTable(
                name: "OceanImportDocsUpdates",
                schema: "customs");

            migrationBuilder.DropTable(
                name: "OceanImportHouseSupplementary",
                schema: "customs");

            migrationBuilder.DropTable(
                name: "OceanImportSupplementary",
                schema: "customs");

            migrationBuilder.DropTable(
                name: "OceanImportHouses",
                schema: "customs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanImportDetails_ShipmentType",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OceanImportDetails_StorageFreeTime",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropIndex(
                name: "IX_CustomsUpdateLogs_HouseId",
                schema: "customs",
                table: "CustomsUpdateLogs");

            migrationBuilder.DropColumn(
                name: "ShipmentType",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "StorageFreeTime",
                schema: "customs",
                table: "OceanImportDetails");

            migrationBuilder.DropColumn(
                name: "HouseId",
                schema: "customs",
                table: "CustomsUpdateLogs");
        }
    }
}
