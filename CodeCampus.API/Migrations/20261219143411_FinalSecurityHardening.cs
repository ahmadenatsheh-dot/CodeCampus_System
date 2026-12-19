using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CodeCampus.API.Migrations
{
    /// <inheritdoc />
    public partial class FinalSecurityHardening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EmailVerificationFailedAttempts",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TokenVersion",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                table: "Exams",
                type: "varchar(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAnswers_ExamAttemptId_QuestionId",
                table: "StudentAnswers",
                columns: new[] { "ExamAttemptId", "QuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sections_CourseId_SemesterId_SectionNumber",
                table: "Sections",
                columns: new[] { "CourseId", "SemesterId", "SectionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Exams_SectionId_Title",
                table: "Exams",
                columns: new[] { "SectionId", "Title" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamAttempts_ExamId_StudentId_AttemptNumber",
                table: "ExamAttempts",
                columns: new[] { "ExamId", "StudentId", "AttemptNumber" },
                unique: true);

            migrationBuilder.DropIndex(
                name: "IX_StudentAnswers_ExamAttemptId",
                table: "StudentAnswers");

            migrationBuilder.DropIndex(
                name: "IX_Sections_CourseId",
                table: "Sections");

            migrationBuilder.DropIndex(
                name: "IX_Exams_SectionId",
                table: "Exams");

            migrationBuilder.DropIndex(
                name: "IX_ExamAttempts_ExamId",
                table: "ExamAttempts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_StudentAnswers_ExamAttemptId",
                table: "StudentAnswers",
                column: "ExamAttemptId");

            migrationBuilder.CreateIndex(
                name: "IX_Sections_CourseId",
                table: "Sections",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_Exams_SectionId",
                table: "Exams",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamAttempts_ExamId",
                table: "ExamAttempts",
                column: "ExamId");

            migrationBuilder.DropIndex(
                name: "IX_StudentAnswers_ExamAttemptId_QuestionId",
                table: "StudentAnswers");

            migrationBuilder.DropIndex(
                name: "IX_Sections_CourseId_SemesterId_SectionNumber",
                table: "Sections");

            migrationBuilder.DropIndex(
                name: "IX_Exams_SectionId_Title",
                table: "Exams");

            migrationBuilder.DropIndex(
                name: "IX_ExamAttempts_ExamId_StudentId_AttemptNumber",
                table: "ExamAttempts");

            migrationBuilder.DropColumn(
                name: "EmailVerificationFailedAttempts",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "TokenVersion",
                table: "Users");

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                table: "Exams",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(150)",
                oldMaxLength: 150)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }
    }
}