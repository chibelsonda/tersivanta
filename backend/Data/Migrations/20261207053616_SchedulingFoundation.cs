using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tersivanta.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SchedulingFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeSpan>(
                name: "EndTime",
                table: "ClassOfferings",
                type: "interval",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InstructorName",
                table: "ClassOfferings",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MeetingDays",
                table: "ClassOfferings",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RoomCode",
                table: "ClassOfferings",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<TimeSpan>(
                name: "StartTime",
                table: "ClassOfferings",
                type: "interval",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndTime",
                table: "ClassOfferings");

            migrationBuilder.DropColumn(
                name: "InstructorName",
                table: "ClassOfferings");

            migrationBuilder.DropColumn(
                name: "MeetingDays",
                table: "ClassOfferings");

            migrationBuilder.DropColumn(
                name: "RoomCode",
                table: "ClassOfferings");

            migrationBuilder.DropColumn(
                name: "StartTime",
                table: "ClassOfferings");
        }
    }
}
