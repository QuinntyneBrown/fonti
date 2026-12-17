using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fonti.Infrastructure.Catalog.Migrations
{
    /// <inheritdoc />
    public partial class AddAdapters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Adapter",
                table: "Sources",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AdapterTestedAt",
                table: "Sources",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxSize",
                table: "Sources",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Adapter",
                table: "Sources");

            migrationBuilder.DropColumn(
                name: "AdapterTestedAt",
                table: "Sources");

            migrationBuilder.DropColumn(
                name: "MaxSize",
                table: "Sources");
        }
    }
}
