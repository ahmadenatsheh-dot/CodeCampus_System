﻿using System.IdentityModel.Tokens.Jwt;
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

        private static readonly string DummyPasswordHash =
            BCrypt.Net.BCrypt.HashPassword("CodeCampus_Dummy_Timing_Guard_#2026");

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

        // Accounts created by an administrator are activated immediately and do not
        // require a registration email code. Login still uses the normal 2FA flow.
        public async Task<AuthMessageResponseDto> CreateStudentByAdminAsync(RegisterStudentDto dto)
        {
            string normalizedEmail = NormalizeAndValidateEmail(dto.Email);
            await EnsureEmailNotTakenAsync(normalizedEmail);

            string? studentNumber = string.IsNullOrWhiteSpace(dto.StudentNumber)
                ? null
                : dto.StudentNumber.Trim();

            if (studentNumber != null &&
                await db.Students.AnyAsync(s => s.StudentNumber == studentNumber))
                throw new InvalidOperationException("Student number is already registered.");

            var student = new Student(
                dto.FullName.Trim(),
                normalizedEmail,
                BCrypt.Net.BCrypt.HashPassword(dto.Password),
                studentNumber);

            student.ConfirmEmail();
            db.Students.Add(student);
            await db.SaveChangesAsync();

            return new AuthMessageResponseDto
            {
                Email = student.Email,
                Message = "Student account created and activated. A 2FA code will be required at login."
            };
        }

        public async Task<AuthMessageResponseDto> CreateInstructorByAdminAsync(RegisterInstructorDto dto)
        {
            string normalizedEmail = NormalizeAndValidateEmail(dto.Email);
            await EnsureEmailNotTakenAsync(normalizedEmail);

            var instructor = new Instructor(
                dto.FullName.Trim(),
                normalizedEmail,
                BCrypt.Net.BCrypt.HashPassword(dto.Password));

            instructor.ConfirmEmail();
            db.Instructors.Add(instructor);
            await db.SaveChangesAsync();

            return new AuthMessageResponseDto
            {
                Email = instructor.Email,
                Message = "Instructor account created and activated. A 2FA code will be required at login."
            };
        }

        public async Task<AuthMessageResponseDto> ConfirmEmailAsync(ConfirmEmailDto dto)
        {
            string normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);

            if (user == null || user.IsEmailConfirmed)
                throw new UnauthorizedAccessException("Invalid email or verification code.");

            if (string.IsNullOrWhiteSpace(user.EmailVerificationCodeHash) ||
                !user.EmailVerificationCodeExpiresAt.HasValue ||
                user.EmailVerificationCodeExpiresAt.Value < DateTime.UtcNow)
            {
                throw new UnauthorizedAccessException("Verification code has expired. Please request a new code.");
            }

            if (user.EmailVerificationFailedAttempts >= 5)
            {
                user.ClearEmailVerificationCode();
                await db.SaveChangesAsync();
                throw new UnauthorizedAccessException("Too many invalid attempts. Please request a new verification code.");
            }

            if (!BCrypt.Net.BCrypt.Verify(dto.Code.Trim(), user.EmailVerificationCodeHash))
            {
                user.RecordFailedEmailVerificationAttempt();
                await db.SaveChangesAsync();
                throw new UnauthorizedAccessException("Invalid email or verification code.");
            }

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
            string normalizedEmail = dto.Email.Trim().ToLowerInvariant();

            var genericResponse = new AuthMessageResponseDto
            {
                Email = normalizedEmail,
                Message = "If an unconfirmed account matches this email, a new 6-digit verification code has been sent."
            };

            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);
            if (user == null || user.IsEmailConfirmed)
                return genericResponse;

            // مهلة 60 ثانية بين كل طلب لنفس الحساب (الصلاحية الكاملة 15 دقيقة)
            if (user.EmailVerificationCodeExpiresAt.HasValue &&
                user.EmailVerificationCodeExpiresAt.Value > DateTime.UtcNow.AddMinutes(14))
            {
                return genericResponse;
            }

            string code = GenerateSixDigitCode();
            user.SetEmailVerificationCode(BCrypt.Net.BCrypt.HashPassword(code), DateTime.UtcNow.AddMinutes(15));
            await db.SaveChangesAsync();

            try
            {
                await emailService.SendVerificationCodeAsync(user.Email, user.FullName, code);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to resend verification email for user ID {UserId}.", user.Id);
                user.ClearEmailVerificationCode();
                await db.SaveChangesAsync();
            }

            return genericResponse;
        }

        public async Task<AuthMessageResponseDto> LoginAsync(LoginDto dto)
        {
            string normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);

            if (user == null)
            {
                // مقارنة وهمية لتقليل فرق التوقيت ومنع كشف وجود الإيميل
                BCrypt.Net.BCrypt.Verify(dto.Password, DummyPasswordHash);
                throw new UnauthorizedAccessException("Invalid email or password.");
            }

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

            // مهلة 60 ثانية بين إرسال أكواد 2FA لنفس الحساب (الصلاحية الكاملة 5 دقائق)
            if (user.TwoFactorCodeExpiresAt.HasValue &&
                user.TwoFactorCodeExpiresAt.Value > DateTime.UtcNow.AddMinutes(4))
            {
                await db.SaveChangesAsync();
                return new AuthMessageResponseDto
                {
                    Email = user.Email,
                    RequiresTwoFactor = true,
                    Message = "A 2FA verification code was recently sent to your email. Please use it or wait a minute to request a new one."
                };
            }

            string twoFactorCode = GenerateSixDigitCode();
            user.SetTwoFactorCode(BCrypt.Net.BCrypt.HashPassword(twoFactorCode), DateTime.UtcNow.AddMinutes(5));
            await db.SaveChangesAsync();

            try
            {
                await emailService.SendTwoFactorCodeAsync(user.Email, user.FullName, twoFactorCode);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send 2FA email for user ID {UserId}.", user.Id);
                user.ClearTwoFactorCode();
                await db.SaveChangesAsync();
                throw new InvalidOperationException("Failed to send 2FA verification email. Please try again later.");
            }

            return new AuthMessageResponseDto
            {
                Email = user.Email,
                RequiresTwoFactor = true,
                Message = "A 6-digit 2FA verification code has been sent to your email."
            };
        }

        public async Task<AuthResponseDto> VerifyTwoFactorAsync(VerifyTwoFactorDto dto)
        {
            string normalizedEmail = dto.Email.Trim().ToLowerInvariant();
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
            string normalizedEmail = dto.Email.Trim().ToLowerInvariant();

            var genericResponse = new AuthMessageResponseDto
            {
                Email = normalizedEmail,
                Message = "If an active, confirmed account matches this email, a 6-digit password reset code has been sent."
            };

            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);
            if (user == null || !user.IsEmailConfirmed || !user.IsActive)
                return genericResponse;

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
            string normalizedEmail = dto.Email.Trim().ToLowerInvariant();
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
            user.IncrementTokenVersion();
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

            if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
                throw new ArgumentException("Current password is incorrect.");

            if (dto.NewPassword == dto.CurrentPassword)
                throw new ArgumentException("New password must be different from your current password.");

            user.SetPasswordHash(BCrypt.Net.BCrypt.HashPassword(dto.NewPassword));
            user.IncrementTokenVersion();
            user.ClearPasswordResetCode();
            user.ClearTwoFactorCode();
            user.ResetFailedLoginAttempts();
            await db.SaveChangesAsync();

            await SendPasswordChangedNotificationSafelyAsync(user);

            return new AuthMessageResponseDto
            {
                Email = user.Email,
                Message = "Password changed successfully. Please log in again with your new password."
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
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role.ToString(),
                IsActive = user.IsActive,
                IsEmailConfirmed = user.IsEmailConfirmed,
                CreatedAt = user.CreatedAt,
                StudentNumber = user is Student student ? student.StudentNumber : null
            };
        }

        public async Task<AuthMessageResponseDto> SetStudentNumberAsync(int userId, SetStudentNumberDto dto)
        {
            var student = await db.Students.FirstOrDefaultAsync(s => s.Id == userId);
            if (student == null || !student.IsActive)
                throw new UnauthorizedAccessException("Student account was not found or is inactive.");

            if (!string.IsNullOrWhiteSpace(student.StudentNumber))
                throw new InvalidOperationException("A student number has already been set for this account.");

            string number = dto.StudentNumber.Trim();
            if (string.IsNullOrWhiteSpace(number))
                throw new ArgumentException("Student number cannot be empty.");

            bool exists = await db.Students.AnyAsync(s => s.Id != userId && s.StudentNumber == number);
            if (exists)
                throw new InvalidOperationException("Student number is already registered.");

            student.StudentNumber = number;
            await db.SaveChangesAsync();

            return new AuthMessageResponseDto
            {
                Email = student.Email,
                Message = "Student number saved successfully."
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
            string normalized = email.Trim().ToLowerInvariant();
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
                new Claim(ClaimTypes.Role, role),
                new Claim("tv", user.TokenVersion.ToString())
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
                FullName = user.FullName,
                Email = user.Email,
                Role = role
            };
        }
    }
}