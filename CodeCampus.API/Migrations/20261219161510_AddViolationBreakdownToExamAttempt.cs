using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CodeCampus.API.Migrations
{
    /// <inheritdoc />
    public partial class AddViolationBreakdownToExamAttempt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CopyPasteViolations",
                table: "ExamAttempts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ScreenshotViolations",
                table: "ExamAttempts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TabExitViolations",
                table: "ExamAttempts",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CopyPasteViolations",
                table: "ExamAttempts");

            migrationBuilder.DropColumn(
                name: "ScreenshotViolations",
                table: "ExamAttempts");

            migrationBuilder.DropColumn(
                name: "TabExitViolations",
                table: "ExamAttempts");
        }
    }
}
