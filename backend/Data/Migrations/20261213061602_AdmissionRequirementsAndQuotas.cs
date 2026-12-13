using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tersivanta.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdmissionRequirementsAndQuotas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "ApplicationRequirements",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "EvidenceDocumentId",
                table: "ApplicationRequirements",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsRequired",
                table: "ApplicationRequirements",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "ApplicationRequirements",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "VerificationNote",
                table: "ApplicationRequirements",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApplicantType",
                table: "AdmissionRequirements",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "AdmissionRequirements",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE "AdmissionRequirements" SET "IsActive" = TRUE;

                UPDATE "ApplicationRequirements" AS application
                SET "Code" = template."Code",
                    "Name" = template."Name",
                    "IsRequired" = template."IsRequired"
                FROM "AdmissionRequirements" AS template
                WHERE template."Id" = application."AdmissionRequirementId";
                """);

            migrationBuilder.CreateTable(
                name: "AdmissionQuotas",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AcademicTermId = table.Column<long>(type: "bigint", nullable: false),
                    CampusId = table.Column<long>(type: "bigint", nullable: false),
                    ProgramId = table.Column<long>(type: "bigint", nullable: false),
                    SeatLimit = table.Column<int>(type: "integer", nullable: true),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionQuotas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdmissionQuotas_AcademicTerms_AcademicTermId",
                        column: x => x.AcademicTermId,
                        principalTable: "AcademicTerms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionQuotas_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionQuotas_Programs_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "Programs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationRequirements_EvidenceDocumentId",
                table: "ApplicationRequirements",
                column: "EvidenceDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionQuotas_AcademicTermId_CampusId_ProgramId",
                table: "AdmissionQuotas",
                columns: new[] { "AcademicTermId", "CampusId", "ProgramId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionQuotas_CampusId",
                table: "AdmissionQuotas",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionQuotas_ProgramId",
                table: "AdmissionQuotas",
                column: "ProgramId");

            migrationBuilder.AddForeignKey(
                name: "FK_ApplicationRequirements_AdmissionDocuments_EvidenceDocument~",
                table: "ApplicationRequirements",
                column: "EvidenceDocumentId",
                principalTable: "AdmissionDocuments",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ApplicationRequirements_AdmissionDocuments_EvidenceDocument~",
                table: "ApplicationRequirements");

            migrationBuilder.DropTable(
                name: "AdmissionQuotas");

            migrationBuilder.DropIndex(
                name: "IX_ApplicationRequirements_EvidenceDocumentId",
                table: "ApplicationRequirements");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "ApplicationRequirements");

            migrationBuilder.DropColumn(
                name: "EvidenceDocumentId",
                table: "ApplicationRequirements");

            migrationBuilder.DropColumn(
                name: "IsRequired",
                table: "ApplicationRequirements");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "ApplicationRequirements");

            migrationBuilder.DropColumn(
                name: "VerificationNote",
                table: "ApplicationRequirements");

            migrationBuilder.DropColumn(
                name: "ApplicantType",
                table: "AdmissionRequirements");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "AdmissionRequirements");
        }
    }
}
