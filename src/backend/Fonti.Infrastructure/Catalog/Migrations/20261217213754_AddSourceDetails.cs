using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fonti.Infrastructure.Catalog.Migrations
{
    /// <summary>
    /// Counts source IDs up and adds what is recorded about a source. The tables are made again
    /// rather than changed, because no earlier version of Fonti could save a source.
    /// </summary>
    public partial class AddSourceDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "SourceTopics");
            migrationBuilder.DropTable(name: "Sources");

            migrationBuilder.CreateTable(
                name: "Sources",
                columns: table => new
                {
                    Number = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    EntryUrl = table.Column<string>(type: "TEXT", nullable: false),
                    CanonicalUrl = table.Column<string>(type: "TEXT", nullable: false),
                    Type = table.Column<string>(type: "TEXT", nullable: false),
                    State = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    Reason = table.Column<string>(type: "TEXT", nullable: true),
                    Access = table.Column<string>(type: "TEXT", nullable: false),
                    TermsUrl = table.Column<string>(type: "TEXT", nullable: true),
                    RobotsVerdict = table.Column<string>(type: "TEXT", nullable: true),
                    RateLimit = table.Column<string>(type: "TEXT", nullable: true),
                    Origin = table.Column<string>(type: "TEXT", nullable: true),
                    SampledAt = table.Column<long>(type: "INTEGER", nullable: true),
                    ApiKeyEnv = table.Column<string>(type: "TEXT", nullable: true),
                    Sample = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_Sources", x => x.Number));

            migrationBuilder.CreateTable(
                name: "SourceTopics",
                columns: table => new
                {
                    SourceNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    TopicsSlug = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SourceTopics", x => new { x.SourceNumber, x.TopicsSlug });
                    table.ForeignKey("FK_SourceTopics_Sources_SourceNumber", x => x.SourceNumber, "Sources", "Number", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_SourceTopics_Topics_TopicsSlug", x => x.TopicsSlug, "Topics", "Slug", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(name: "IX_SourceTopics_TopicsSlug", table: "SourceTopics", column: "TopicsSlug");
            migrationBuilder.CreateIndex(name: "IX_Sources_CanonicalUrl", table: "Sources", column: "CanonicalUrl", unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "SourceTopics");
            migrationBuilder.DropTable(name: "Sources");

            migrationBuilder.CreateTable(
                name: "Sources",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    ApiKeyEnv = table.Column<string>(type: "TEXT", nullable: true),
                    EntryUrl = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    State = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_Sources", x => x.Id));

            migrationBuilder.CreateTable(
                name: "SourceTopics",
                columns: table => new
                {
                    SourceId = table.Column<string>(type: "TEXT", nullable: false),
                    TopicsSlug = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SourceTopics", x => new { x.SourceId, x.TopicsSlug });
                    table.ForeignKey("FK_SourceTopics_Sources_SourceId", x => x.SourceId, "Sources", "Id", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_SourceTopics_Topics_TopicsSlug", x => x.TopicsSlug, "Topics", "Slug", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(name: "IX_SourceTopics_TopicsSlug", table: "SourceTopics", column: "TopicsSlug");
        }
    }
}
