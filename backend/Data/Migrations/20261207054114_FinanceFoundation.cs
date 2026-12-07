using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tersivanta.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class FinanceFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "AcademicTermId",
                table: "LedgerEntries",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                table: "LedgerEntries",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "PostedAtUtc",
                table: "LedgerEntries",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Reference",
                table: "LedgerEntries",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_AcademicTermId",
                table: "LedgerEntries",
                column: "AcademicTermId");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_IdempotencyKey",
                table: "LedgerEntries",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_StudentId",
                table: "LedgerEntries",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_Assessments_AcademicTermId",
                table: "Assessments",
                column: "AcademicTermId");

            migrationBuilder.CreateIndex(
                name: "IX_Assessments_StudentId_AcademicTermId",
                table: "Assessments",
                columns: new[] { "StudentId", "AcademicTermId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Assessments_AcademicTerms_AcademicTermId",
                table: "Assessments",
                column: "AcademicTermId",
                principalTable: "AcademicTerms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Assessments_Students_StudentId",
                table: "Assessments",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerEntries_AcademicTerms_AcademicTermId",
                table: "LedgerEntries",
                column: "AcademicTermId",
                principalTable: "AcademicTerms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerEntries_Students_StudentId",
                table: "LedgerEntries",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Assessments_AcademicTerms_AcademicTermId",
                table: "Assessments");

            migrationBuilder.DropForeignKey(
                name: "FK_Assessments_Students_StudentId",
                table: "Assessments");

            migrationBuilder.DropForeignKey(
                name: "FK_LedgerEntries_AcademicTerms_AcademicTermId",
                table: "LedgerEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_LedgerEntries_Students_StudentId",
                table: "LedgerEntries");

            migrationBuilder.DropIndex(
                name: "IX_LedgerEntries_AcademicTermId",
                table: "LedgerEntries");

            migrationBuilder.DropIndex(
                name: "IX_LedgerEntries_IdempotencyKey",
                table: "LedgerEntries");

            migrationBuilder.DropIndex(
                name: "IX_LedgerEntries_StudentId",
                table: "LedgerEntries");

            migrationBuilder.DropIndex(
                name: "IX_Assessments_AcademicTermId",
                table: "Assessments");

            migrationBuilder.DropIndex(
                name: "IX_Assessments_StudentId_AcademicTermId",
                table: "Assessments");

            migrationBuilder.DropColumn(
                name: "AcademicTermId",
                table: "LedgerEntries");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "LedgerEntries");

            migrationBuilder.DropColumn(
                name: "PostedAtUtc",
                table: "LedgerEntries");

            migrationBuilder.DropColumn(
                name: "Reference",
                table: "LedgerEntries");
        }
    }
}
