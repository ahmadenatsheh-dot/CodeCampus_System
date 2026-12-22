using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CodeCampus.API.Migrations
{
    /// <inheritdoc />
    public partial class SectionAssessments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Courses_Users_OwnerId",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Courses_CourseCode",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Courses_OwnerId",
                table: "Courses");

            migrationBuilder.Sql("ALTER TABLE `Courses` CHANGE COLUMN `OwnerId` `InstructorId` int NULL");

            migrationBuilder.AddColumn<bool>(
                name: "ExactCodeMatch",
                table: "Questions",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "PublishAt",
                table: "Exams",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Exams_Status_PublishAt",
                table: "Exams",
                columns: new[] { "Status", "PublishAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_InstructorId_CourseCode",
                table: "Courses",
                columns: new[] { "InstructorId", "CourseCode" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Courses_Users_InstructorId",
                table: "Courses",
                column: "InstructorId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Courses_Users_InstructorId",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Exams_Status_PublishAt",
                table: "Exams");

            migrationBuilder.DropIndex(
                name: "IX_Courses_InstructorId_CourseCode",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "ExactCodeMatch",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "PublishAt",
                table: "Exams");

            migrationBuilder.Sql("ALTER TABLE `Courses` CHANGE COLUMN `InstructorId` `OwnerId` int NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_CourseCode",
                table: "Courses",
                column: "CourseCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Courses_OwnerId",
                table: "Courses",
                column: "OwnerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Courses_Users_OwnerId",
                table: "Courses",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
