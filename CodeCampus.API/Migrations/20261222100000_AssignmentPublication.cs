using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using webapi_new;

namespace CodeCampus.API.Migrations;

[DbContext(typeof(AppDbContext)), Migration("20261222100000_AssignmentPublication")]
public sealed class AssignmentPublication : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Status", table: "Assignments", type: "int", nullable: false, defaultValue: 2);
        migrationBuilder.AddColumn<DateTime>(
            name: "PublishAt", table: "Assignments", type: "datetime(6)", nullable: true);
        migrationBuilder.CreateIndex(
            name: "IX_Assignments_Status_PublishAt", table: "Assignments", columns: new[] { "Status", "PublishAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Assignments_Status_PublishAt", table: "Assignments");
        migrationBuilder.DropColumn(name: "Status", table: "Assignments");
        migrationBuilder.DropColumn(name: "PublishAt", table: "Assignments");
    }
}
