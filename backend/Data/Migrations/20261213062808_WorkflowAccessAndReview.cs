using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tersivanta.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class WorkflowAccessAndReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "RequireAdmissionRecommendation",
                table: "Institutions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "RequireIndependentEnrollmentConfirmation",
                table: "Institutions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ApprovedByPublicId",
                table: "Enrollments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RecommendedAtUtc",
                table: "AdmissionApplications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RecommendedByPublicId",
                table: "AdmissionApplications",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "WorkflowRolePermissions",
                columns: table => new
                {
                    InstitutionId = table.Column<long>(type: "bigint", nullable: false),
                    Operation = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Role = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowRolePermissions", x => new { x.InstitutionId, x.Operation, x.Role });
                    table.ForeignKey(
                        name: "FK_WorkflowRolePermissions_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkflowRolePermissions");

            migrationBuilder.DropColumn(
                name: "RequireAdmissionRecommendation",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "RequireIndependentEnrollmentConfirmation",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "ApprovedByPublicId",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "RecommendedAtUtc",
                table: "AdmissionApplications");

            migrationBuilder.DropColumn(
                name: "RecommendedByPublicId",
                table: "AdmissionApplications");
        }
    }
}
