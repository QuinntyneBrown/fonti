using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fonti.Infrastructure.Catalog.Migrations
{
    /// <inheritdoc />
    public partial class AddSourceVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Cursor",
                table: "Sources",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Fingerprints",
                table: "Sources",
                type: "TEXT",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<string>(
                name: "Versions",
                table: "Sources",
                type: "TEXT",
                nullable: false,
                defaultValueSql: "'{}'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Cursor",
                table: "Sources");

            migrationBuilder.DropColumn(
                name: "Fingerprints",
                table: "Sources");

            migrationBuilder.DropColumn(
                name: "Versions",
                table: "Sources");
        }
    }
}
