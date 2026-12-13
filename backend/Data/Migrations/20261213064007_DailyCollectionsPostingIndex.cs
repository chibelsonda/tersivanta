using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tersivanta.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class DailyCollectionsPostingIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_PostedAtUtc_Id",
                table: "LedgerEntries",
                columns: new[] { "PostedAtUtc", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LedgerEntries_PostedAtUtc_Id",
                table: "LedgerEntries");
        }
    }
}
