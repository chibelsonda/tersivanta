using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tersivanta.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class EnrollmentAccessAndPortals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Applicants_Email",
                table: "Applicants");

            migrationBuilder.DropIndex(
                name: "IX_Applicants_InstitutionId",
                table: "Applicants");

            migrationBuilder.DropIndex(
                name: "IX_AdmissionApplications_ApplicantId",
                table: "AdmissionApplications");

            migrationBuilder.AddColumn<long>(
                name: "CampusId",
                table: "Users",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClearanceOffice",
                table: "Users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "DepartmentId",
                table: "Users",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "DepartmentId",
                table: "Programs",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AllowApplicantRegistration",
                table: "Institutions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "AllowSelfEnrollment",
                table: "Institutions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "GradeRecords",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "GradeCorrections",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "Enrollments",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<long>(
                name: "CampusId",
                table: "ClassOfferings",
                type: "bigint",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "ClassOfferings" AS offering
                SET "CampusId" = campus.id
                FROM "AcademicTerms" AS term
                JOIN (
                    SELECT "InstitutionId", MIN("Id") AS id
                    FROM "Campuses"
                    GROUP BY "InstitutionId"
                    HAVING COUNT(*) = 1
                ) AS campus ON campus."InstitutionId" = term."InstitutionId"
                WHERE term."Id" = offering."AcademicTermId" AND offering."CampusId" IS NULL;
                """);

            migrationBuilder.AddColumn<long>(
                name: "AccountId",
                table: "Applicants",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Content",
                table: "AdmissionDocuments",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContentType",
                table: "AdmissionDocuments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AcademicTermId",
                table: "AdmissionApplications",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "AdmissionApplications",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.CreateTable(
                name: "Colleges",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    InstitutionId = table.Column<long>(type: "bigint", nullable: false),
                    CampusId = table.Column<long>(type: "bigint", nullable: true),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Colleges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Colleges_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Colleges_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Departments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    InstitutionId = table.Column<long>(type: "bigint", nullable: false),
                    CollegeId = table.Column<long>(type: "bigint", nullable: true),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Departments_Colleges_CollegeId",
                        column: x => x.CollegeId,
                        principalTable: "Colleges",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Departments_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_CampusId",
                table: "Users",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_DepartmentId",
                table: "Users",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Programs_DepartmentId",
                table: "Programs",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassOfferings_CampusId",
                table: "ClassOfferings",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_Applicants_AccountId",
                table: "Applicants",
                column: "AccountId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Applicants_InstitutionId_Email",
                table: "Applicants",
                columns: new[] { "InstitutionId", "Email" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_AcademicTermId",
                table: "AdmissionApplications",
                column: "AcademicTermId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_ApplicantId_ProgramId_CampusId_Academ~",
                table: "AdmissionApplications",
                columns: new[] { "ApplicantId", "ProgramId", "CampusId", "AcademicTermId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Colleges_CampusId",
                table: "Colleges",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_Colleges_InstitutionId_Code",
                table: "Colleges",
                columns: new[] { "InstitutionId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Departments_CollegeId",
                table: "Departments",
                column: "CollegeId");

            migrationBuilder.CreateIndex(
                name: "IX_Departments_InstitutionId_Code",
                table: "Departments",
                columns: new[] { "InstitutionId", "Code" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AdmissionApplications_AcademicTerms_AcademicTermId",
                table: "AdmissionApplications",
                column: "AcademicTermId",
                principalTable: "AcademicTerms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Applicants_Users_AccountId",
                table: "Applicants",
                column: "AccountId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ClassOfferings_Campuses_CampusId",
                table: "ClassOfferings",
                column: "CampusId",
                principalTable: "Campuses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Programs_Departments_DepartmentId",
                table: "Programs",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Campuses_CampusId",
                table: "Users",
                column: "CampusId",
                principalTable: "Campuses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Departments_DepartmentId",
                table: "Users",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AdmissionApplications_AcademicTerms_AcademicTermId",
                table: "AdmissionApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_Applicants_Users_AccountId",
                table: "Applicants");

            migrationBuilder.DropForeignKey(
                name: "FK_ClassOfferings_Campuses_CampusId",
                table: "ClassOfferings");

            migrationBuilder.DropForeignKey(
                name: "FK_Programs_Departments_DepartmentId",
                table: "Programs");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Campuses_CampusId",
                table: "Users");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Departments_DepartmentId",
                table: "Users");

            migrationBuilder.DropTable(
                name: "Departments");

            migrationBuilder.DropTable(
                name: "Colleges");

            migrationBuilder.DropIndex(
                name: "IX_Users_CampusId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_DepartmentId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Programs_DepartmentId",
                table: "Programs");

            migrationBuilder.DropIndex(
                name: "IX_ClassOfferings_CampusId",
                table: "ClassOfferings");

            migrationBuilder.DropIndex(
                name: "IX_Applicants_AccountId",
                table: "Applicants");

            migrationBuilder.DropIndex(
                name: "IX_Applicants_InstitutionId_Email",
                table: "Applicants");

            migrationBuilder.DropIndex(
                name: "IX_AdmissionApplications_AcademicTermId",
                table: "AdmissionApplications");

            migrationBuilder.DropIndex(
                name: "IX_AdmissionApplications_ApplicantId_ProgramId_CampusId_Academ~",
                table: "AdmissionApplications");

            migrationBuilder.DropColumn(
                name: "CampusId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ClearanceOffice",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "Programs");

            migrationBuilder.DropColumn(
                name: "AllowApplicantRegistration",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "AllowSelfEnrollment",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "GradeRecords");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "GradeCorrections");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "CampusId",
                table: "ClassOfferings");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "Applicants");

            migrationBuilder.DropColumn(
                name: "Content",
                table: "AdmissionDocuments");

            migrationBuilder.DropColumn(
                name: "ContentType",
                table: "AdmissionDocuments");

            migrationBuilder.DropColumn(
                name: "AcademicTermId",
                table: "AdmissionApplications");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "AdmissionApplications");

            migrationBuilder.CreateIndex(
                name: "IX_Applicants_Email",
                table: "Applicants",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Applicants_InstitutionId",
                table: "Applicants",
                column: "InstitutionId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_ApplicantId",
                table: "AdmissionApplications",
                column: "ApplicantId");
        }
    }
}
