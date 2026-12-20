using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fonti.Infrastructure.Catalog.Migrations
{
    /// <inheritdoc />
    public partial class AddAgentJobTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "Tokens",
                table: "AgentJobs",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Tokens",
                table: "AgentJobs");
        }
    }
}
