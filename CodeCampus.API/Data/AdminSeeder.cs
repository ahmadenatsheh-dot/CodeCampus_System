using System.Net.Mail;
using CodeCampus.API.Models_Users;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Data
{
    public static class AdminSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var logger = scope.ServiceProvider
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("AdminSeeder");

            try
            {
                // إذا كان هناك أدمن موجود مسبقاً لا يتم تعديل أي شيء
                if (await db.Admins.AnyAsync())
                    return;

                string? fullName = config["AdminSeed:FullName"]?.Trim();
                string? email = config["AdminSeed:Email"]?.Trim().ToLowerInvariant();
                string? password = config["AdminSeed:Password"];

                if (string.IsNullOrWhiteSpace(fullName) ||
                    string.IsNullOrWhiteSpace(email) ||
                    string.IsNullOrWhiteSpace(password))
                {
                    logger.LogWarning("AdminSeed settings are missing in configuration/User Secrets. No initial admin was created.");
                    return;
                }

                if (!MailAddress.TryCreate(email, out _) || !email.Contains('.'))
                {
                    logger.LogWarning("AdminSeed:Email '{Email}' is not a valid email address. No initial admin was created.", email);
                    return;
                }

                if (password.Length < 8)
                {
                    logger.LogWarning("AdminSeed:Password must be at least 8 characters long. No initial admin was created.");
                    return;
                }

                if (await db.Users.AnyAsync(u => u.Email == email))
                {
                    logger.LogWarning("Cannot seed admin: email '{Email}' is already used by another account.", email);
                    return;
                }

                string passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
                var admin = new Admin(fullName, email, passwordHash);
                admin.ConfirmEmail();

                db.Admins.Add(admin);
                await db.SaveChangesAsync();

                logger.LogInformation("Initial admin account seeded successfully for '{Email}'.", email);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to seed the initial admin account. Check database connection and migrations.");
            }
        }
    }
}