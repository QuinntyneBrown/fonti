using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fonti.Infrastructure.Catalog.Migrations
{
    /// <inheritdoc />
    public partial class MoveSourceMemory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SourceMemories",
                columns: table => new
                {
                    SourceNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    Cursor = table.Column<string>(type: "TEXT", nullable: true),
                    Versions = table.Column<string>(type: "TEXT", nullable: false),
                    Fingerprints = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SourceMemories", x => x.SourceNumber);
                    table.ForeignKey(
                        name: "FK_SourceMemories_Sources_SourceNumber",
                        column: x => x.SourceNumber,
                        principalTable: "Sources",
                        principalColumn: "Number",
                        onDelete: ReferentialAction.Cascade);
                });

            // Each source's memory moves with it, so that its next run is still incremental (L2-017, L2-019).
            migrationBuilder.Sql(
                "INSERT INTO SourceMemories (SourceNumber, Cursor, Versions, Fingerprints) " +
                "SELECT Number, Cursor, Versions, Fingerprints FROM Sources " +
                "WHERE Cursor IS NOT NULL OR Versions <> '{}' OR Fingerprints <> '{}';");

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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

            migrationBuilder.Sql(
                "UPDATE Sources SET " +
                "Cursor = (SELECT Cursor FROM SourceMemories WHERE SourceNumber = Sources.Number), " +
                "Versions = COALESCE((SELECT Versions FROM SourceMemories WHERE SourceNumber = Sources.Number), '{}'), " +
                "Fingerprints = COALESCE((SELECT Fingerprints FROM SourceMemories WHERE SourceNumber = Sources.Number), '{}');");

            migrationBuilder.DropTable(
                name: "SourceMemories");
        }
    }
}
