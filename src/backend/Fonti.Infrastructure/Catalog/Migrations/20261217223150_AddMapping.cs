using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fonti.Infrastructure.Catalog.Migrations
{
    /// <inheritdoc />
    public partial class AddMapping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Mapping",
                table: "Sources",
                type: "TEXT",
                nullable: false,
                defaultValueSql: "'{}'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Mapping",
                table: "Sources");
        }
    }
}
