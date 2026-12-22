using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CodeCampus.API.Migrations
{
    /// <inheritdoc />
    public partial class TeachingWorkspace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DisplayName",
                table: "Sections",
                type: "varchar(100)",
                maxLength: 100,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "OwnerId",
                table: "Courses",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CourseStaff",
                columns: table => new
                {
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    TeachingTeamId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseStaff", x => new { x.CourseId, x.TeachingTeamId });
                    table.ForeignKey(
                        name: "FK_CourseStaff_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CourseStaff_Users_TeachingTeamId",
                        column: x => x.TeachingTeamId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_OwnerId",
                table: "Courses",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseStaff_TeachingTeamId",
                table: "CourseStaff",
                column: "TeachingTeamId");

            migrationBuilder.AddForeignKey(
                name: "FK_Courses_Users_OwnerId",
                table: "Courses",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Courses_Users_OwnerId",
                table: "Courses");

            migrationBuilder.DropTable(
                name: "CourseStaff");

            migrationBuilder.DropIndex(
                name: "IX_Courses_OwnerId",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "DisplayName",
                table: "Sections");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "Courses");
        }
    }
}
