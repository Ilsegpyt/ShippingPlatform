using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Operations.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOperationSourceCustomsClearance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Operations_Source",
                table: "Operations");

            migrationBuilder.AlterColumn<string>(
                name: "Source",
                table: "Operations",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "form",
                oldClrType: typeof(string),
                oldType: "nvarchar(8)",
                oldMaxLength: 8,
                oldDefaultValue: "form");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Operations_Source",
                table: "Operations",
                sql: "[Source] IN ('form', 'import', 'fcl', 'customsclearance')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Operations_Source",
                table: "Operations");

            migrationBuilder.AlterColumn<string>(
                name: "Source",
                table: "Operations",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "form",
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldDefaultValue: "form");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Operations_Source",
                table: "Operations",
                sql: "[Source] IN ('form', 'import', 'fcl')");
        }
    }
}
