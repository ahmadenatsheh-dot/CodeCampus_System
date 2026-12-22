using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CodeCampus.API.Migrations
{
    /// <inheritdoc />
    public partial class OversightAndResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Suspended",
                table: "Users",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "SuspendedUntil",
                table: "Users",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ManuallyAdjusted",
                table: "ExamAttempts",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "AccountActions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ActorId = table.Column<int>(type: "int", nullable: true),
                    Actor = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Action = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    OccurredAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Until = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountActions", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ExamEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    AttemptId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    EventKey = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamEvents_ExamAttempts_AttemptId",
                        column: x => x.AttemptId,
                        principalTable: "ExamAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Users_FullName_Id",
                table: "Users",
                columns: new[] { "FullName", "Id" })
                .Annotation("MySql:IndexPrefixLength", new[] { 100, 0 });

            migrationBuilder.CreateIndex(
                name: "IX_Users_Role_FullName_Id",
                table: "Users",
                columns: new[] { "Role", "FullName", "Id" })
                .Annotation("MySql:IndexPrefixLength", new[] { 0, 100, 0 });

            migrationBuilder.CreateIndex(
                name: "IX_Users_Suspended_SuspendedUntil",
                table: "Users",
                columns: new[] { "Suspended", "SuspendedUntil" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamAttempts_ExamId_IsSubmitted_StudentId",
                table: "ExamAttempts",
                columns: new[] { "ExamId", "IsSubmitted", "StudentId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamAttempts_IsSubmitted_ExpiresAt",
                table: "ExamAttempts",
                columns: new[] { "IsSubmitted", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountActions_UserId_Id",
                table: "AccountActions",
                columns: new[] { "UserId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamEvents_AttemptId_EventKey",
                table: "ExamEvents",
                columns: new[] { "AttemptId", "EventKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamEvents_AttemptId_Id",
                table: "ExamEvents",
                columns: new[] { "AttemptId", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountActions");

            migrationBuilder.DropTable(
                name: "ExamEvents");

            migrationBuilder.DropIndex(
                name: "IX_Users_FullName_Id",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_Role_FullName_Id",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_Suspended_SuspendedUntil",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_ExamAttempts_ExamId_IsSubmitted_StudentId",
                table: "ExamAttempts");

            migrationBuilder.DropIndex(
                name: "IX_ExamAttempts_IsSubmitted_ExpiresAt",
                table: "ExamAttempts");

            migrationBuilder.DropColumn(
                name: "Suspended",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "SuspendedUntil",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ManuallyAdjusted",
                table: "ExamAttempts");
        }
    }
}
