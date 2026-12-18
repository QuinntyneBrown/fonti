using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fonti.Infrastructure.Catalog.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignBudgets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BudgetDay",
                table: "Campaigns",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxRequestsPerDay",
                table: "Campaigns",
                type: "INTEGER",
                nullable: false,
                defaultValue: 20000); // Campaigns started before budgets get the default of L2-046.

            migrationBuilder.AddColumn<long>(
                name: "MaxTokensPerDay",
                table: "Campaigns",
                type: "INTEGER",
                nullable: false,
                defaultValue: 2000000L);

            migrationBuilder.AddColumn<int>(
                name: "RequestsToday",
                table: "Campaigns",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SourcesFailed",
                table: "Campaigns",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "TokensToday",
                table: "Campaigns",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "WaitingUntil",
                table: "Campaigns",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BudgetDay",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "MaxRequestsPerDay",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "MaxTokensPerDay",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "RequestsToday",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "SourcesFailed",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "TokensToday",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "WaitingUntil",
                table: "Campaigns");
        }
    }
}
