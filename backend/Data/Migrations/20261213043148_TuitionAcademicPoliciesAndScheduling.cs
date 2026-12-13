using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tersivanta.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class TuitionAcademicPoliciesAndScheduling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CurriculumCourses_ProgramId_SubjectId",
                table: "CurriculumCourses");

            migrationBuilder.AddColumn<bool>(
                name: "IsCorequisite",
                table: "SubjectPrerequisites",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "CurriculumVersionId",
                table: "Students",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CorrectsPaymentId",
                table: "LedgerEntries",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "GradeMaximum",
                table: "Institutions",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 100m);

            migrationBuilder.AddColumn<decimal>(
                name: "GradeMinimum",
                table: "Institutions",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "HonorsGrade",
                table: "Institutions",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LowerGradesAreBetter",
                table: "Institutions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "MaximumEnrollmentUnits",
                table: "Institutions",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 30m);

            migrationBuilder.AddColumn<decimal>(
                name: "PassingGrade",
                table: "Institutions",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 75m);

            migrationBuilder.AddColumn<bool>(
                name: "RequireGraduationClearance",
                table: "Institutions",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RequiredNstpUnits",
                table: "Institutions",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 2m);

            migrationBuilder.AddColumn<bool>(
                name: "HonorsEligible",
                table: "GraduationEvaluations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "HonorsThreshold",
                table: "GraduationEvaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WeightedAverage",
                table: "GraduationEvaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "GraduationApprovals",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "DocumentRequests",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<long>(
                name: "CurriculumVersionId",
                table: "CurriculumCourses",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ClassroomId",
                table: "ClassOfferings",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresLaboratory",
                table: "ClassOfferings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "AssessedUnits",
                table: "Assessments",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FixedTuition",
                table: "Assessments",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MiscellaneousFee",
                table: "Assessments",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TuitionPerUnit",
                table: "Assessments",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Classrooms",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CampusId = table.Column<long>(type: "bigint", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Capacity = table.Column<int>(type: "integer", nullable: false),
                    IsLaboratory = table.Column<bool>(type: "boolean", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Classrooms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Classrooms_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CurriculumVersions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProgramId = table.Column<long>(type: "bigint", nullable: false),
                    Label = table.Column<string>(type: "text", nullable: false),
                    IsCurrent = table.Column<bool>(type: "boolean", nullable: false),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CurriculumVersions_Programs_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "Programs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EnrollmentAmendments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EnrollmentId = table.Column<long>(type: "bigint", nullable: false),
                    ActorPublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    PreviousOfferings = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    CurrentOfferings = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    PreviousUnits = table.Column<decimal>(type: "numeric", nullable: false),
                    CurrentUnits = table.Column<decimal>(type: "numeric", nullable: false),
                    PreviousAssessment = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    CurrentAssessment = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnrollmentAmendments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EnrollmentAmendments_Enrollments_EnrollmentId",
                        column: x => x.EnrollmentId,
                        principalTable: "Enrollments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EnrollmentWaitlist",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EnrollmentId = table.Column<long>(type: "bigint", nullable: false),
                    ClassOfferingId = table.Column<long>(type: "bigint", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnrollmentWaitlist", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EnrollmentWaitlist_ClassOfferings_ClassOfferingId",
                        column: x => x.ClassOfferingId,
                        principalTable: "ClassOfferings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnrollmentWaitlist_Enrollments_EnrollmentId",
                        column: x => x.EnrollmentId,
                        principalTable: "Enrollments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TuitionFeeSchedules",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AcademicTermId = table.Column<long>(type: "bigint", nullable: false),
                    ProgramId = table.Column<long>(type: "bigint", nullable: true),
                    TuitionPerUnit = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    FixedTuition = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    MiscellaneousFee = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TuitionFeeSchedules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TuitionFeeSchedules_AcademicTerms_AcademicTermId",
                        column: x => x.AcademicTermId,
                        principalTable: "AcademicTerms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TuitionFeeSchedules_Programs_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "Programs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                INSERT INTO "CurriculumVersions" ("ProgramId", "Label", "IsCurrent", "PublishedAtUtc", "PublicId", "CreatedAtUtc")
                SELECT "ProgramId", 'Existing curriculum', TRUE, CURRENT_TIMESTAMP, gen_random_uuid(), CURRENT_TIMESTAMP
                FROM "CurriculumCourses"
                GROUP BY "ProgramId";

                UPDATE "CurriculumCourses" AS course
                SET "CurriculumVersionId" = version."Id"
                FROM "CurriculumVersions" AS version
                WHERE version."ProgramId" = course."ProgramId" AND version."IsCurrent";

                UPDATE "Students" AS student
                SET "CurriculumVersionId" = version."Id"
                FROM "CurriculumVersions" AS version
                WHERE version."ProgramId" = student."ProgramId" AND version."IsCurrent";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Students_CurriculumVersionId",
                table: "Students",
                column: "CurriculumVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_CorrectsPaymentId",
                table: "LedgerEntries",
                column: "CorrectsPaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumCourses_CurriculumVersionId",
                table: "CurriculumCourses",
                column: "CurriculumVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumCourses_ProgramId_CurriculumVersionId_SubjectId",
                table: "CurriculumCourses",
                columns: new[] { "ProgramId", "CurriculumVersionId", "SubjectId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_ClassOfferings_ClassroomId",
                table: "ClassOfferings",
                column: "ClassroomId");

            migrationBuilder.CreateIndex(
                name: "IX_Classrooms_CampusId_Code",
                table: "Classrooms",
                columns: new[] { "CampusId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumVersions_ProgramId",
                table: "CurriculumVersions",
                column: "ProgramId",
                unique: true,
                filter: "\"IsCurrent\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumVersions_ProgramId_Label",
                table: "CurriculumVersions",
                columns: new[] { "ProgramId", "Label" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentAmendments_EnrollmentId",
                table: "EnrollmentAmendments",
                column: "EnrollmentId");

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentWaitlist_ClassOfferingId_Id",
                table: "EnrollmentWaitlist",
                columns: new[] { "ClassOfferingId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentWaitlist_EnrollmentId_ClassOfferingId",
                table: "EnrollmentWaitlist",
                columns: new[] { "EnrollmentId", "ClassOfferingId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TuitionFeeSchedules_AcademicTermId_ProgramId",
                table: "TuitionFeeSchedules",
                columns: new[] { "AcademicTermId", "ProgramId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_TuitionFeeSchedules_ProgramId",
                table: "TuitionFeeSchedules",
                column: "ProgramId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClassOfferings_Classrooms_ClassroomId",
                table: "ClassOfferings",
                column: "ClassroomId",
                principalTable: "Classrooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CurriculumCourses_CurriculumVersions_CurriculumVersionId",
                table: "CurriculumCourses",
                column: "CurriculumVersionId",
                principalTable: "CurriculumVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerEntries_LedgerEntries_CorrectsPaymentId",
                table: "LedgerEntries",
                column: "CorrectsPaymentId",
                principalTable: "LedgerEntries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Students_CurriculumVersions_CurriculumVersionId",
                table: "Students",
                column: "CurriculumVersionId",
                principalTable: "CurriculumVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClassOfferings_Classrooms_ClassroomId",
                table: "ClassOfferings");

            migrationBuilder.DropForeignKey(
                name: "FK_CurriculumCourses_CurriculumVersions_CurriculumVersionId",
                table: "CurriculumCourses");

            migrationBuilder.DropForeignKey(
                name: "FK_LedgerEntries_LedgerEntries_CorrectsPaymentId",
                table: "LedgerEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_Students_CurriculumVersions_CurriculumVersionId",
                table: "Students");

            migrationBuilder.DropTable(
                name: "Classrooms");

            migrationBuilder.DropTable(
                name: "CurriculumVersions");

            migrationBuilder.DropTable(
                name: "EnrollmentAmendments");

            migrationBuilder.DropTable(
                name: "EnrollmentWaitlist");

            migrationBuilder.DropTable(
                name: "TuitionFeeSchedules");

            migrationBuilder.DropIndex(
                name: "IX_Students_CurriculumVersionId",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_LedgerEntries_CorrectsPaymentId",
                table: "LedgerEntries");

            migrationBuilder.DropIndex(
                name: "IX_CurriculumCourses_CurriculumVersionId",
                table: "CurriculumCourses");

            migrationBuilder.DropIndex(
                name: "IX_CurriculumCourses_ProgramId_CurriculumVersionId_SubjectId",
                table: "CurriculumCourses");

            migrationBuilder.DropIndex(
                name: "IX_ClassOfferings_ClassroomId",
                table: "ClassOfferings");

            migrationBuilder.DropColumn(
                name: "IsCorequisite",
                table: "SubjectPrerequisites");

            migrationBuilder.DropColumn(
                name: "CurriculumVersionId",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "CorrectsPaymentId",
                table: "LedgerEntries");

            migrationBuilder.DropColumn(
                name: "GradeMaximum",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "GradeMinimum",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "HonorsGrade",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "LowerGradesAreBetter",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "MaximumEnrollmentUnits",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "PassingGrade",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "RequireGraduationClearance",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "RequiredNstpUnits",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "HonorsEligible",
                table: "GraduationEvaluations");

            migrationBuilder.DropColumn(
                name: "HonorsThreshold",
                table: "GraduationEvaluations");

            migrationBuilder.DropColumn(
                name: "WeightedAverage",
                table: "GraduationEvaluations");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "GraduationApprovals");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "DocumentRequests");

            migrationBuilder.DropColumn(
                name: "CurriculumVersionId",
                table: "CurriculumCourses");

            migrationBuilder.DropColumn(
                name: "ClassroomId",
                table: "ClassOfferings");

            migrationBuilder.DropColumn(
                name: "RequiresLaboratory",
                table: "ClassOfferings");

            migrationBuilder.DropColumn(
                name: "AssessedUnits",
                table: "Assessments");

            migrationBuilder.DropColumn(
                name: "FixedTuition",
                table: "Assessments");

            migrationBuilder.DropColumn(
                name: "MiscellaneousFee",
                table: "Assessments");

            migrationBuilder.DropColumn(
                name: "TuitionPerUnit",
                table: "Assessments");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumCourses_ProgramId_SubjectId",
                table: "CurriculumCourses",
                columns: new[] { "ProgramId", "SubjectId" },
                unique: true);
        }
    }
}
