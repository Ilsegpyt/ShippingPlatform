using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Operations.Infrastructure.Migrations
{
    /// <summary>
    /// Adds [FtlShipments].[FullAddress] for databases built purely from EF migrations.
    /// The model snapshot (and database/init/05_Operations.sql) already declare this column, but no earlier
    /// migration created it, so the change is applied idempotently and the snapshot is unchanged.
    /// </summary>
    public partial class AddFtlFullAddress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF COL_LENGTH(N'[FtlShipments]', N'FullAddress') IS NULL
                BEGIN
                    ALTER TABLE [FtlShipments] ADD [FullAddress] nvarchar(500) NULL;
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally a no-op: the target models of earlier migrations already include
            // FtlShipments.FullAddress, so dropping it on rollback would desynchronise the schema
            // from those models and destroy stored addresses.
        }
    }
}
