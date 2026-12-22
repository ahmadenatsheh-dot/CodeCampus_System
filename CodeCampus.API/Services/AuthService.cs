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
    public partial class AuthService : IAuthService
    {
        private readonly TimeProvider clock;
        private DateTime Utc => clock.GetUtcNow().UtcDateTime;
        private T WithCooldown<T>(T exception, DateTime? next, bool expired = false, int? errors = null) where T : Exception
        {
            if(errors.HasValue) exception.Data["OtpRemaining"] = Math.Max(0, 3-errors.Value);
            if (expired) exception.Data["OtpExpired"] = true;
            if (next is DateTime deadline)
                exception.Data["OtpWait"] = Math.Max(0, (int)Math.Ceiling((deadline - Utc).TotalSeconds));
            return exception;
        }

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
            ILogger<AuthService> logger, TimeProvider? timeProvider = null)
        {
            clock = timeProvider ?? TimeProvider.System;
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

        public Task<AuthMessageResponseDto> RegisterInstructorAsync(RegisterInstructorDto dto)
            => CreateInstructorByAdminAsync(dto);

        public async Task<AuthMessageResponseDto> RegisterStudentAsync(RegisterStudentDto dto)
        {
            string normalizedEmail = NormalizeAndValidateEmail(dto.Email);
            await EnsureEmailNotTakenAsync(normalizedEmail);

            string? studentNumber = string.IsNullOrWhiteSpace(dto.StudentNumber)
                ? null
                : dto.StudentNumber.Trim();
            ValidateAcademic(normalizedEmail, studentNumber);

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
            ValidateAcademic(normalizedEmail, studentNumber);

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

            instructor.EmployeeNumber = await EmployeeAsync(dto.EmployeeNumber);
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

            user.RequireVerificationAllowed(OtpUse.Activation, Utc);
            if (string.IsNullOrWhiteSpace(user.EmailVerificationCodeHash) ||
                !user.EmailVerificationCodeExpiresAt.HasValue ||
                user.EmailVerificationCodeExpiresAt.Value <= Utc)
            {
                throw WithCooldown(new UnauthorizedAccessException("Verification code has expired. Please request a new code."), user.EmailResendAt, true);
            }

            if (!BCrypt.Net.BCrypt.Verify(dto.Code.Trim(), user.EmailVerificationCodeHash))
            {
                user.RecordFailedEmailVerificationAttempt(Utc);
                await db.SaveChangesAsync();
                user.RequireVerificationAllowed(OtpUse.Activation, Utc);
                throw WithCooldown(new UnauthorizedAccessException("Invalid email or verification code."), user.EmailResendAt, user.EmailVerificationCodeHash == null, user.EmailVerificationFailedAttempts);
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

            // The resend deadline is independent of the remaining verification attempts.
            if (user.ResendIn(OtpUse.Activation, Utc) > 0)
            {
                return genericResponse;
            }

            string code = GenerateSixDigitCode();
            user.SetEmailVerificationCode(BCrypt.Net.BCrypt.HashPassword(code), Utc.AddMinutes(User.Lifetime(OtpUse.Activation)));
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
            {
                BCrypt.Net.BCrypt.Verify(dto.Password, DummyPasswordHash);
                throw new UnauthorizedAccessException("Invalid email or password.");
            }

            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                user.RecordFailedLogin();
                await db.SaveChangesAsync();
                throw new UnauthorizedAccessException("Invalid email or password.");
            }

            if (!user.IsEmailConfirmed)
                throw new UnauthorizedAccessException("Please confirm your email address before logging in.");


            if (user.IsSuspended) throw new UnauthorizedAccessException("Account suspended.");
            if (!user.IsActive)
                throw new UnauthorizedAccessException("Account is currently inactive.");

            user.ResetFailedLoginAttempts();

            // The resend deadline is independent of the remaining verification attempts.
            user.RequireVerificationAllowed(OtpUse.Login, Utc);
            if (user.ResendIn(OtpUse.Login, Utc) > 0)
            {
                await db.SaveChangesAsync();
                return new AuthMessageResponseDto
                {
                    Email = user.Email,
                    RequiresTwoFactor = true,
                    Message = "A 2FA verification code was recently sent to your email. Please wait before requesting another code."
                };
            }

            string twoFactorCode = GenerateSixDigitCode();
            user.SetTwoFactorCode(BCrypt.Net.BCrypt.HashPassword(twoFactorCode), Utc.AddMinutes(User.Lifetime(OtpUse.Login)));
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

            if (user.IsSuspended) throw new UnauthorizedAccessException("Account suspended.");
            if (!user.IsEmailConfirmed || !user.IsActive)
                throw new UnauthorizedAccessException("Account is not active or email is not confirmed.");

            user.RequireVerificationAllowed(OtpUse.Login, Utc);
            if (string.IsNullOrWhiteSpace(user.TwoFactorCodeHash) ||
                !user.TwoFactorCodeExpiresAt.HasValue ||
                user.TwoFactorCodeExpiresAt.Value <= Utc)
            {
                throw WithCooldown(new UnauthorizedAccessException("2FA code has expired. Please log in again."), user.TwoFactorResendAt, true);
            }

            if (!BCrypt.Net.BCrypt.Verify(dto.Code.Trim(), user.TwoFactorCodeHash))
            {
                user.RecordWrongTwoFactorCode(Utc);
                await db.SaveChangesAsync();
                user.RequireVerificationAllowed(OtpUse.Login, Utc);
                throw WithCooldown(new UnauthorizedAccessException("Invalid 2FA code."), user.TwoFactorResendAt, user.TwoFactorCodeHash == null, user.TwoFactorErrors);
            }

            user.VerificationSucceeded(OtpUse.Login);
            user.ClearTwoFactorCode();
            user.ResetFailedLoginAttempts();
            await db.SaveChangesAsync();

            return GenerateAuthResponse(user, user.Role.ToString());
        }

        public async Task<AuthMessageResponseDto> ForgotPasswordAsync(ForgotPasswordDto dto)
        {
            var user = await LookupAsync(dto);
            if (user != null) await SendChallengeAsync(user, "reset");
            return new AuthMessageResponseDto { Message = "If the account matches, a code was sent." };
        }

        public async Task<AuthMessageResponseDto> ResetPasswordAsync(ResetPasswordDto dto)
        {
            var user = await LookupAsync(dto) ?? throw new ArgumentException("Invalid reset ticket.");
            CheckTicket(user, dto.Ticket, "reset");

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

            CheckTicket(user, dto.Ticket, "change");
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
                EmployeeNumber = (user as Instructor)?.EmployeeNumber,
                StudentNumber = user is Student student ? student.StudentNumber : null
            };
        }

        public async Task<AuthMessageResponseDto> SetStudentNumberAsync(int userId, SetStudentNumberDto dto)
        {
            var student = await db.Students.FirstOrDefaultAsync(s => s.Id == userId);
            if (student == null || !student.IsActive)
                throw new UnauthorizedAccessException("Student account was not found or is inactive.");

            ValidateAcademic(student.Email, dto.StudentNumber.Trim());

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
                Utc.AddMinutes(User.Lifetime(OtpUse.Activation))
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