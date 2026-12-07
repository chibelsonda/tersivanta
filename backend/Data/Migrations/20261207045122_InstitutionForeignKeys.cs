using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tersivanta.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InstitutionForeignKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Applicants_InstitutionId",
                table: "Applicants",
                column: "InstitutionId");

            migrationBuilder.AddForeignKey(
                name: "FK_AcademicTerms_Institutions_InstitutionId",
                table: "AcademicTerms",
                column: "InstitutionId",
                principalTable: "Institutions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Applicants_Institutions_InstitutionId",
                table: "Applicants",
                column: "InstitutionId",
                principalTable: "Institutions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Programs_Institutions_InstitutionId",
                table: "Programs",
                column: "InstitutionId",
                principalTable: "Institutions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Subjects_Institutions_InstitutionId",
                table: "Subjects",
                column: "InstitutionId",
                principalTable: "Institutions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AcademicTerms_Institutions_InstitutionId",
                table: "AcademicTerms");

            migrationBuilder.DropForeignKey(
                name: "FK_Applicants_Institutions_InstitutionId",
                table: "Applicants");

            migrationBuilder.DropForeignKey(
                name: "FK_Programs_Institutions_InstitutionId",
                table: "Programs");

            migrationBuilder.DropForeignKey(
                name: "FK_Subjects_Institutions_InstitutionId",
                table: "Subjects");

            migrationBuilder.DropIndex(
                name: "IX_Applicants_InstitutionId",
                table: "Applicants");
        }
    }
}
