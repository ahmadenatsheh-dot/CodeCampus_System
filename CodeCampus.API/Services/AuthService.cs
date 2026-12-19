using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CodeCampus.API.DTOs;
using CodeCampus.API.Models;
using CodeCampus.API.Models_Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using webapi_new;

namespace CodeCampus.API.Services
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext db;
        private readonly IConfiguration config;
        private readonly IEmailService emailService;
        private readonly ILogger<AuthService> logger;

        private static readonly HashSet<string> BlockedEmailDomains = new(StringComparer.OrdinalIgnoreCase)
        {
            "example.com", "example.org", "example.net",
            "test.com", "localhost", "invalid", "fake.com",
            "mailinator.com", "tempmail.com", "temp-mail.org",
            "guerrillamail.com", "10minutemail.com", "yopmail.com",
            "trashmail.com", "throwawaymail.com", "sharklasers.com"
        };

        public AuthService(
            AppDbContext db,
            IConfiguration config,
            IEmailService emailService,
            ILogger<AuthService> logger)
        {
            this.db = db;
            this.config = config;
            this.emailService = emailService;
            this.logger = logger;
        }

        public async Task<AuthMessageResponseDto> SetupFirstAdminAsync(SetupFirstAdminDto dto)
        {
            string configuredKey = config["AdminSetup:SetupKey"] ?? string.Empty;
            if (string.IsNullOrWhiteSpace(configuredKey))
                throw new InvalidOperationException("Admin setup key is not configured on the server.");

            if (!SecureEquals(dto.SetupKey.Trim(), configuredKey.Trim()))
                throw new UnauthorizedAccessException("Invalid setup key.");

            bool adminExists = await db.Admins.AnyAsync();
            if (adminExists)
                throw new InvalidOperationException("An Admin account already exists. Use register-admin instead.");

            string normalizedEmail = NormalizeAndValidateEmail(dto.Email);
            await EnsureEmailNotTakenAsync(normalizedEmail);

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
            var admin = new Admin(dto.FullName.Trim(), normalizedEmail, passwordHash);

            await SaveUserAndSendVerificationAsync(admin, () => db.Admins.Add(admin), () => db.Admins.Remove(admin));

            return new AuthMessageResponseDto
            {
                Email = admin.Email,
                Message = "Admin account created. Please check your email to confirm your account before logging in."
            };
        }

        public async Task<AuthMessageResponseDto> RegisterAdminAsync(RegisterAdminDto dto)
        {
            string normalizedEmail = NormalizeAndValidateEmail(dto.Email);
            await EnsureEmailNotTakenAsync(normalizedEmail);

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
            var admin = new Admin(dto.FullName.Trim(), normalizedEmail, passwordHash);

            await SaveUserAndSendVerificationAsync(admin, () => db.Admins.Add(admin), () => db.Admins.Remove(admin));

            return new AuthMessageResponseDto
            {
                Email = admin.Email,
                Message = "Admin account created. A verification code has been sent to the email."
            };
        }

        public async Task<AuthMessageResponseDto> RegisterInstructorAsync(RegisterInstructorDto dto)
        {
            string normalizedEmail = NormalizeAndValidateEmail(dto.Email);
            await EnsureEmailNotTakenAsync(normalizedEmail);

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
            var instructor = new Instructor(dto.FullName.Trim(), normalizedEmail, passwordHash);

            await SaveUserAndSendVerificationAsync(instructor, () => db.Instructors.Add(instructor), () => db.Instructors.Remove(instructor));

            return new AuthMessageResponseDto
            {
                Email = instructor.Email,
                Message = "Instructor account created. A verification code has been sent to the email."
            };
        }

        public async Task<AuthMessageResponseDto> RegisterStudentAsync(RegisterStudentDto dto)
        {
            string normalizedEmail = NormalizeAndValidateEmail(dto.Email);
            await EnsureEmailNotTakenAsync(normalizedEmail);

            string? studentNumber = string.IsNullOrWhiteSpace(dto.StudentNumber)
                ? null
                : dto.StudentNumber.Trim();

            if (studentNumber != null)
            {
                bool studentNumberExists = await db.Students.AnyAsync(s => s.StudentNumber == studentNumber);
                if (studentNumberExists)
                    throw new InvalidOperationException("Student number is already registered.");
            }

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
            var student = new Student(dto.FullName.Trim(), normalizedEmail, passwordHash, studentNumber);

            await SaveUserAndSendVerificationAsync(student, () => db.Students.Add(student), () => db.Students.Remove(student));

            return new AuthMessageResponseDto
            {
                Email = student.Email,
                Message = "Registration successful. Please check your email for the 6-digit verification code."
            };
        }

        public async Task<AuthMessageResponseDto> ConfirmEmailAsync(ConfirmEmailDto dto)
        {
            string normalizedEmail = dto.Email.Trim().ToLower();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);

            if (user == null)
                throw new UnauthorizedAccessException("Invalid email or verification code.");

            if (user.IsEmailConfirmed)
                throw new InvalidOperationException("Email is already confirmed.");

            if (string.IsNullOrWhiteSpace(user.EmailVerificationCodeHash) ||
                !user.EmailVerificationCodeExpiresAt.HasValue ||
                user.EmailVerificationCodeExpiresAt.Value < DateTime.UtcNow)
            {
                throw new UnauthorizedAccessException("Verification code has expired. Please request a new code.");
            }

            if (!BCrypt.Net.BCrypt.Verify(dto.Code.Trim(), user.EmailVerificationCodeHash))
                throw new UnauthorizedAccessException("Invalid verification code.");

            user.ConfirmEmail();
            await db.SaveChangesAsync();

            return new AuthMessageResponseDto
            {
                Email = user.Email,
                Message = "Email confirmed successfully. You can now log in."
            };
        }

        public async Task<AuthMessageResponseDto> ResendVerificationCodeAsync(ResendVerificationDto dto)
        {
            string normalizedEmail = dto.Email.Trim().ToLower();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);

            if (user == null)
                throw new KeyNotFoundException("Account not found.");

            if (user.IsEmailConfirmed)
                throw new InvalidOperationException("Email is already confirmed.");

            string code = GenerateSixDigitCode();
            user.SetEmailVerificationCode(BCrypt.Net.BCrypt.HashPassword(code), DateTime.UtcNow.AddMinutes(15));
            await db.SaveChangesAsync();

            await emailService.SendVerificationCodeAsync(user.Email, user.FullName, code);

            return new AuthMessageResponseDto
            {
                Email = user.Email,
                Message = "A new verification code has been sent to your email."
            };
        }

        public async Task<AuthMessageResponseDto> LoginAsync(LoginDto dto)
        {
            string normalizedEmail = dto.Email.Trim().ToLower();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);

            if (user == null)
                throw new UnauthorizedAccessException("Invalid email or password.");

            if (user.IsLockedOut)
                throw new UnauthorizedAccessException("Account is temporarily locked due to multiple failed attempts. Please try again later.");

            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                user.RecordFailedLogin();
                await db.SaveChangesAsync();
                throw new UnauthorizedAccessException("Invalid email or password.");
            }

            if (!user.IsEmailConfirmed)
                throw new UnauthorizedAccessException("Please confirm your email address before logging in.");

            if (!user.IsActive)
                throw new UnauthorizedAccessException("Account is currently inactive.");

            user.ResetFailedLoginAttempts();

            string twoFactorCode = GenerateSixDigitCode();
            user.SetTwoFactorCode(BCrypt.Net.BCrypt.HashPassword(twoFactorCode), DateTime.UtcNow.AddMinutes(5));
            await db.SaveChangesAsync();

            await emailService.SendTwoFactorCodeAsync(user.Email, user.FullName, twoFactorCode);

            return new AuthMessageResponseDto
            {
                Email = user.Email,
                RequiresTwoFactor = true,
                Message = "A 6-digit 2FA verification code has been sent to your email."
            };
        }

        public async Task<AuthResponseDto> VerifyTwoFactorAsync(VerifyTwoFactorDto dto)
        {
            string normalizedEmail = dto.Email.Trim().ToLower();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);

            if (user == null)
                throw new UnauthorizedAccessException("Invalid email or 2FA code.");

            if (user.IsLockedOut)
                throw new UnauthorizedAccessException("Account is temporarily locked. Please try again later.");

            if (!user.IsEmailConfirmed || !user.IsActive)
                throw new UnauthorizedAccessException("Account is not active or email is not confirmed.");

            if (string.IsNullOrWhiteSpace(user.TwoFactorCodeHash) ||
                !user.TwoFactorCodeExpiresAt.HasValue ||
                user.TwoFactorCodeExpiresAt.Value < DateTime.UtcNow)
            {
                throw new UnauthorizedAccessException("2FA code has expired. Please log in again.");
            }

            if (!BCrypt.Net.BCrypt.Verify(dto.Code.Trim(), user.TwoFactorCodeHash))
            {
                user.RecordFailedLogin();
                await db.SaveChangesAsync();
                throw new UnauthorizedAccessException("Invalid 2FA code.");
            }

            user.ClearTwoFactorCode();
            user.ResetFailedLoginAttempts();
            await db.SaveChangesAsync();

            return GenerateAuthResponse(user, user.Role.ToString());
        }

        public async Task<AuthMessageResponseDto> ForgotPasswordAsync(ForgotPasswordDto dto)
        {
            string normalizedEmail = dto.Email.Trim().ToLower();

            // رسالة عامة موحّدة دائماً لمنع كشف وجود الإيميل في النظام (Anti-Enumeration)
            var genericResponse = new AuthMessageResponseDto
            {
                Email = normalizedEmail,
                Message = "If an active, confirmed account matches this email, a 6-digit password reset code has been sent."
            };

            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);
            if (user == null || !user.IsEmailConfirmed || !user.IsActive)
                return genericResponse;

            // مهلة 60 ثانية بين كل طلب إرسال لنفس الحساب (الصلاحية الكاملة 15 دقيقة)
            if (user.PasswordResetCodeExpiresAt.HasValue &&
                user.PasswordResetCodeExpiresAt.Value > DateTime.UtcNow.AddMinutes(14))
            {
                return genericResponse;
            }

            string resetCode = GenerateSixDigitCode();
            user.SetPasswordResetCode(
                BCrypt.Net.BCrypt.HashPassword(resetCode),
                DateTime.UtcNow.AddMinutes(15)
            );
            await db.SaveChangesAsync();

            try
            {
                await emailService.SendPasswordResetCodeAsync(user.Email, user.FullName, resetCode);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send password reset email for user ID {UserId}.", user.Id);
                user.ClearPasswordResetCode();
                await db.SaveChangesAsync();
            }

            return genericResponse;
        }

        public async Task<AuthMessageResponseDto> ResetPasswordAsync(ResetPasswordDto dto)
        {
            string normalizedEmail = dto.Email.Trim().ToLower();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);

            if (user == null || !user.IsEmailConfirmed || !user.IsActive)
                throw new UnauthorizedAccessException("Invalid email or reset code.");

            if (string.IsNullOrWhiteSpace(user.PasswordResetCodeHash) ||
                !user.PasswordResetCodeExpiresAt.HasValue ||
                user.PasswordResetCodeExpiresAt.Value < DateTime.UtcNow)
            {
                throw new UnauthorizedAccessException("Invalid or expired reset code. Please request a new one.");
            }

            if (user.PasswordResetFailedAttempts >= 5)
            {
                user.ClearPasswordResetCode();
                await db.SaveChangesAsync();
                throw new UnauthorizedAccessException("Too many invalid attempts. Please request a new reset code.");
            }

            if (!BCrypt.Net.BCrypt.Verify(dto.Code.Trim(), user.PasswordResetCodeHash))
            {
                user.RecordFailedPasswordResetAttempt();
                await db.SaveChangesAsync();
                throw new UnauthorizedAccessException("Invalid or expired reset code.");
            }

            if (BCrypt.Net.BCrypt.Verify(dto.NewPassword, user.PasswordHash))
                throw new ArgumentException("New password must be different from your current password.");

            user.SetPasswordHash(BCrypt.Net.BCrypt.HashPassword(dto.NewPassword));
            user.ClearPasswordResetCode();
            user.ClearTwoFactorCode();
            user.ResetFailedLoginAttempts();
            await db.SaveChangesAsync();

            await SendPasswordChangedNotificationSafelyAsync(user);

            return new AuthMessageResponseDto
            {
                Email = user.Email,
                Message = "Password has been reset successfully. You can now log in with your new password."
            };
        }

        public async Task<AuthMessageResponseDto> ChangePasswordAsync(int userId, ChangePasswordDto dto)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null || !user.IsActive)
                throw new UnauthorizedAccessException("Account is not active or was not found.");

            // إرجاع 400 (ArgumentException) حتى لا يُعامل خطأ كلمة المرور الحالية كـ JWT منتهي (401)
            if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
                throw new ArgumentException("Current password is incorrect.");

            if (dto.NewPassword == dto.CurrentPassword)
                throw new ArgumentException("New password must be different from your current password.");

            user.SetPasswordHash(BCrypt.Net.BCrypt.HashPassword(dto.NewPassword));
            user.ClearPasswordResetCode();
            user.ClearTwoFactorCode();
            user.ResetFailedLoginAttempts();
            await db.SaveChangesAsync();

            await SendPasswordChangedNotificationSafelyAsync(user);

            return new AuthMessageResponseDto
            {
                Email = user.Email,
                Message = "Password changed successfully."
            };
        }

        public async Task<CurrentUserDto> GetCurrentUserAsync(int userId)
        {
            var user = await db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null || !user.IsActive)
                throw new UnauthorizedAccessException("Account is not active or was not found.");

            return new CurrentUserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role.ToString(),
                IsActive = user.IsActive,
                IsEmailConfirmed = user.IsEmailConfirmed,
                CreatedAt = user.CreatedAt,
                StudentNumber = user is Student student ? student.StudentNumber : null
            };
        }

        private async Task SendPasswordChangedNotificationSafelyAsync(User user)
        {
            try
            {
                await emailService.SendPasswordChangedNotificationAsync(user.Email, user.FullName);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Password changed for user ID {UserId}, but notification email failed.", user.Id);
            }
        }

        private async Task SaveUserAndSendVerificationAsync(User user, Action addAction, Action removeAction)
        {
            string verificationCode = GenerateSixDigitCode();
            user.SetEmailVerificationCode(
                BCrypt.Net.BCrypt.HashPassword(verificationCode),
                DateTime.UtcNow.AddMinutes(15)
            );

            addAction();
            await db.SaveChangesAsync();

            try
            {
                await emailService.SendVerificationCodeAsync(user.Email, user.FullName, verificationCode);
            }
            catch
            {
                removeAction();
                await db.SaveChangesAsync();
                throw new InvalidOperationException("Failed to send verification email. Please verify your email address and SMTP settings.");
            }
        }

        private static string NormalizeAndValidateEmail(string email)
        {
            string normalized = email.Trim().ToLower();
            int atIndex = normalized.LastIndexOf('@');
            if (atIndex <= 0 || atIndex == normalized.Length - 1)
                throw new ArgumentException("Invalid email address.");

            string domain = normalized[(atIndex + 1)..];
            if (BlockedEmailDomains.Contains(domain) || domain.EndsWith(".test") || domain.EndsWith(".local"))
                throw new ArgumentException("Default, placeholder, or disposable email addresses are not allowed.");

            return normalized;
        }

        private async Task EnsureEmailNotTakenAsync(string normalizedEmail)
        {
            bool emailExists = await db.Users.AnyAsync(u => u.Email == normalizedEmail);
            if (emailExists)
                throw new InvalidOperationException("Email is already registered.");
        }

        private static string GenerateSixDigitCode()
        {
            return RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        }

        private static bool SecureEquals(string a, string b)
        {
            byte[] aBytes = Encoding.UTF8.GetBytes(a);
            byte[] bBytes = Encoding.UTF8.GetBytes(b);
            return aBytes.Length == bBytes.Length && CryptographicOperations.FixedTimeEquals(aBytes, bBytes);
        }

        private AuthResponseDto GenerateAuthResponse(User user, string role)
        {
            var jwtKey = config["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key is not configured.");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, role)
            };

            var token = new JwtSecurityToken(
                issuer: config["Jwt:Issuer"],
                audience: config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(6),
                signingCredentials: creds
            );

            return new AuthResponseDto
            {
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = role
            };
        }
    }
}