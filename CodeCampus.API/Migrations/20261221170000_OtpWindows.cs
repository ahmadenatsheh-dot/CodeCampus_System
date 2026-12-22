using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using webapi_new;
namespace CodeCampus.API.Migrations;

[DbContext(typeof(AppDbContext)), Migration("20261221170000_OtpWindows")]
public sealed class OtpWindows : Migration
{
    protected override void Up(MigrationBuilder migration) =>
        migration.AddColumn<string>(name: "OtpWindows", table: "Users", type: "longtext", nullable: true);
    protected override void Down(MigrationBuilder migration) =>
        migration.DropColumn(name: "OtpWindows", table: "Users");
}
