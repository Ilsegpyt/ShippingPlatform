using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Operations.Infrastructure.Migrations
{
    /// <summary>
    /// Adds [ExportDetails].[IsDeleted] (mirroring [Operations].[IsDeleted]) and re-filters
    /// UX_ExportDetails_BookingNumber so soft-deleted operations no longer block reuse of a booking number.
    /// Written idempotently because database/init/05_Operations.sql may have applied it already.
    /// </summary>
    public partial class AddExportDetailsIsDeletedForBookingIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ExportDetails_BookingNumber' AND object_id = OBJECT_ID(N'[ExportDetails]'))
                    DROP INDEX [UX_ExportDetails_BookingNumber] ON [ExportDetails];
                """);

            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[ExportDetails]', N'IsDeleted') IS NULL
                    ALTER TABLE [ExportDetails] ADD [IsDeleted] bit NOT NULL CONSTRAINT [DF_ExportDetails_IsDeleted] DEFAULT CAST(0 AS bit);
                """);

            // Dynamic SQL: the column may have been added in this same batch.
            migrationBuilder.Sql(
                """
                EXEC(N'UPDATE ed SET ed.[IsDeleted] = o.[IsDeleted]
                       FROM [ExportDetails] ed
                       INNER JOIN [Operations] o ON o.[Id] = ed.[OperationId]
                       WHERE ed.[IsDeleted] <> o.[IsDeleted];');
                """);

            migrationBuilder.Sql(
                """
                EXEC(N'CREATE UNIQUE INDEX [UX_ExportDetails_BookingNumber] ON [ExportDetails] ([BookingNumber]) WHERE [IsDeleted] = 0 AND [BookingNumber] IS NOT NULL');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_ExportDetails_BookingNumber",
                table: "ExportDetails");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "ExportDetails");

            // Note: fails if a soft-deleted and an active operation share a booking number.
            migrationBuilder.CreateIndex(
                name: "UX_ExportDetails_BookingNumber",
                table: "ExportDetails",
                column: "BookingNumber",
                unique: true,
                filter: "[BookingNumber] IS NOT NULL");
        }
    }
}
