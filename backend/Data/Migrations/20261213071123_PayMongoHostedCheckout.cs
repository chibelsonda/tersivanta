using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tersivanta.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class PayMongoHostedCheckout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_StudentId",
                table: "PaymentTransactions");

            migrationBuilder.AddColumn<string>(
                name: "HostedCheckoutKeyFingerprint",
                table: "PaymentTransactions",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HostedCheckoutLiveMode",
                table: "PaymentTransactions",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "HostedCheckoutMethods",
                table: "PaymentTransactions",
                type: "text[]",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HostedCheckoutReturnUrl",
                table: "PaymentTransactions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HostedCheckoutUrl",
                table: "PaymentTransactions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProviderPaymentId",
                table: "PaymentTransactions",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "PaymentTransactions",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_OpenCheckout",
                table: "PaymentTransactions",
                columns: new[] { "StudentId", "AcademicTermId" },
                unique: true,
                filter: "\"HostedCheckoutLiveMode\" IS NOT NULL AND \"Status\" IN ('Creating', 'Pending')");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_Provider_ProviderPaymentId",
                table: "PaymentTransactions",
                columns: new[] { "Provider", "ProviderPaymentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_PublicId",
                table: "PaymentTransactions",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_StudentId_AcademicTermId",
                table: "PaymentTransactions",
                columns: new[] { "StudentId", "AcademicTermId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_OpenCheckout",
                table: "PaymentTransactions");

            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_Provider_ProviderPaymentId",
                table: "PaymentTransactions");

            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_PublicId",
                table: "PaymentTransactions");

            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_StudentId_AcademicTermId",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "HostedCheckoutKeyFingerprint",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "HostedCheckoutLiveMode",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "HostedCheckoutMethods",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "HostedCheckoutReturnUrl",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "HostedCheckoutUrl",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "ProviderPaymentId",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "PaymentTransactions");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_StudentId",
                table: "PaymentTransactions",
                column: "StudentId");
        }
    }
}
