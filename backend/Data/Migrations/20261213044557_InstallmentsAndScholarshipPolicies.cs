using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tersivanta.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InstallmentsAndScholarshipPolicies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsRenewal",
                table: "ScholarshipApplications",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "PolicyVersionId",
                table: "ScholarshipApplications",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AssessmentInstallments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AssessmentId = table.Column<long>(type: "bigint", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentInstallments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssessmentInstallments_Assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "Assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ScholarshipPolicies",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ScholarshipProgramId = table.Column<long>(type: "bigint", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    MaximumAward = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    AllowStacking = table.Column<bool>(type: "boolean", nullable: false),
                    CoversTuition = table.Column<bool>(type: "boolean", nullable: false),
                    CoversStipend = table.Column<bool>(type: "boolean", nullable: false),
                    AllowRenewal = table.Column<bool>(type: "boolean", nullable: false),
                    QualifyingGrade = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScholarshipPolicies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScholarshipPolicies_ScholarshipPrograms_ScholarshipProgramId",
                        column: x => x.ScholarshipProgramId,
                        principalTable: "ScholarshipPrograms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                INSERT INTO "ScholarshipPolicies" ("ScholarshipProgramId", "Version", "MaximumAward", "AllowStacking",
                    "CoversTuition", "CoversStipend", "AllowRenewal", "PublicId", "CreatedAtUtc")
                SELECT "Id", 1, "MaxAward", "AllowStacking", TRUE, TRUE, FALSE, gen_random_uuid(), CURRENT_TIMESTAMP
                FROM "ScholarshipPrograms";

                UPDATE "ScholarshipApplications" AS application
                SET "PolicyVersionId" = policy."Id"
                FROM "ScholarshipPolicies" AS policy
                WHERE policy."ScholarshipProgramId" = application."ScholarshipProgramId" AND policy."Version" = 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_ScholarshipApplications_PolicyVersionId",
                table: "ScholarshipApplications",
                column: "PolicyVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentInstallments_AssessmentId_Sequence",
                table: "AssessmentInstallments",
                columns: new[] { "AssessmentId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScholarshipPolicies_ScholarshipProgramId_Version",
                table: "ScholarshipPolicies",
                columns: new[] { "ScholarshipProgramId", "Version" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ScholarshipApplications_ScholarshipPolicies_PolicyVersionId",
                table: "ScholarshipApplications",
                column: "PolicyVersionId",
                principalTable: "ScholarshipPolicies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ScholarshipApplications_ScholarshipPolicies_PolicyVersionId",
                table: "ScholarshipApplications");

            migrationBuilder.DropTable(
                name: "AssessmentInstallments");

            migrationBuilder.DropTable(
                name: "ScholarshipPolicies");

            migrationBuilder.DropIndex(
                name: "IX_ScholarshipApplications_PolicyVersionId",
                table: "ScholarshipApplications");

            migrationBuilder.DropColumn(
                name: "IsRenewal",
                table: "ScholarshipApplications");

            migrationBuilder.DropColumn(
                name: "PolicyVersionId",
                table: "ScholarshipApplications");
        }
    }
}
