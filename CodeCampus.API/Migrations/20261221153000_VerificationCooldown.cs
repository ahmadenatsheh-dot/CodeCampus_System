using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using webapi_new;
namespace CodeCampus.API.Migrations;

[DbContext(typeof(AppDbContext)), Migration("20261221153000_VerificationCooldown")]
public sealed class VerificationCooldown : Migration
{
    protected override void Up(MigrationBuilder migration)
    {
        migration.Sql("""
        ALTER TABLE Users ADD EmailResendAt datetime(6) NULL,
          ADD RecoveryResendAt datetime(6) NULL, ADD TwoFactorResendAt datetime(6) NULL,
          ADD TwoFactorErrors int NOT NULL DEFAULT 0;
        UPDATE Users SET
          EmailResendAt = DATE_SUB(EmailVerificationCodeExpiresAt, INTERVAL 14 MINUTE),
          RecoveryResendAt = DATE_SUB(PasswordResetCodeExpiresAt, INTERVAL 14 MINUTE),
          TwoFactorResendAt = DATE_SUB(TwoFactorCodeExpiresAt, INTERVAL 4 MINUTE)
        WHERE EmailVerificationCodeExpiresAt IS NOT NULL OR PasswordResetCodeExpiresAt IS NOT NULL
           OR TwoFactorCodeExpiresAt IS NOT NULL;
        """);
    }
    protected override void Down(MigrationBuilder migration) =>
        migration.Sql("ALTER TABLE Users DROP COLUMN EmailResendAt, DROP COLUMN RecoveryResendAt, DROP COLUMN TwoFactorResendAt, DROP COLUMN TwoFactorErrors;");
}
