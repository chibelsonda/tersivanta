using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tersivanta.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CollectionReconciliationHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CollectionReconciliations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    InstitutionId = table.Column<long>(type: "bigint", nullable: false),
                    CampusId = table.Column<long>(type: "bigint", nullable: true),
                    DepartmentId = table.Column<long>(type: "bigint", nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    RecordedByUserId = table.Column<long>(type: "bigint", nullable: false),
                    RecordedByName = table.Column<string>(type: "text", nullable: false),
                    SnapshotToken = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EntryCount = table.Column<long>(type: "bigint", nullable: false),
                    LedgerPayments = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    LedgerRefunds = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    LedgerReversals = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    VerifiedNet = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    SourceReference = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollectionReconciliations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CollectionReconciliations_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CollectionReconciliations_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CollectionReconciliations_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CollectionReconciliations_Users_RecordedByUserId",
                        column: x => x.RecordedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CollectionReconciliations_CampusId",
                table: "CollectionReconciliations",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_CollectionReconciliations_DepartmentId",
                table: "CollectionReconciliations",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_CollectionReconciliations_InstitutionId_CampusId_Department~",
                table: "CollectionReconciliations",
                columns: new[] { "InstitutionId", "CampusId", "DepartmentId", "Date", "Revision" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_CollectionReconciliations_PublicId",
                table: "CollectionReconciliations",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CollectionReconciliations_RecordedByUserId",
                table: "CollectionReconciliations",
                column: "RecordedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CollectionReconciliations");
        }
    }
}
