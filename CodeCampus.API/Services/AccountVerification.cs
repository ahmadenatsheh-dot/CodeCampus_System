using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using CodeCampus.API.DTOs;
using CodeCampus.API.Models;
using CodeCampus.API.Models_Users;
using Microsoft.EntityFrameworkCore;

namespace CodeCampus.API.Services;

public partial class AuthService
{
    private void ValidateAcademic(string email, string? number)
    {
        if (number == null) return;
        var parts = email.Split('@');
        var domains = config.GetSection("Academic:StudentDomains").Get<string[]>() ?? ["students.example.edu"];
        if (parts.Length != 2 || !Regex.IsMatch(number, "^[0-9]{1,50}$") ||
            !domains.Contains(parts[1], StringComparer.OrdinalIgnoreCase) ||
            parts[0] != number)
            throw new ArgumentException("Academic email must match the student number.");
    }

    private async Task<string?> EmployeeAsync(string? value, int except = 0)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        string no = value.Trim().ToUpperInvariant();
        if (!Regex.IsMatch(no, "^[A-Z0-9-]{1,32}$") || !no.Any(char.IsDigit))
            throw new ArgumentException("Invalid staff number.");
        if (await db.Instructors.AnyAsync(i => i.Id != except && i.EmployeeNumber == no))
            throw new InvalidOperationException("Staff number already registered.");
        return no;
    }

    public async Task SetEmployeeAsync(int userId, EmployeeNumberDto dto)
    {
        var instructor = await db.Instructors.SingleAsync(i => i.Id == userId && i.IsActive);
        instructor.EmployeeNumber = await EmployeeAsync(dto.EmployeeNumber, userId);
        await db.SaveChangesAsync();
    }

    public async Task<AuthMessageResponseDto> ApplyInstructorAsync(RegisterInstructorDto dto)
    {
        string email = NormalizeAndValidateEmail(dto.Email);
        await EnsureEmailNotTakenAsync(email);
        var teacher = new Instructor(dto.FullName, email, BCrypt.Net.BCrypt.HashPassword(dto.Password))
        {
            EmployeeNumber = await EmployeeAsync(dto.EmployeeNumber)
        };
        await SaveUserAndSendVerificationAsync(teacher, () => db.Instructors.Add(teacher), () => db.Instructors.Remove(teacher));
        return new AuthMessageResponseDto { Email = email, Message = "Check your email." };
    }

    private async Task<User?> LookupAsync(ForgotPasswordDto request)
    {
        var email = request.Email?.Trim().ToLowerInvariant();
        var number = request.Number?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(email) && string.IsNullOrEmpty(number))
            throw new ArgumentException("Email or number required.");
        IQueryable<User> users = request.Role switch
        {
            "Student" => db.Students.Where(s => string.IsNullOrEmpty(number) || s.StudentNumber == number),
            "Instructor" => db.Instructors.Where(i => string.IsNullOrEmpty(number) || i.EmployeeNumber == number),
            "Admin" when string.IsNullOrEmpty(number) => db.Admins,
            null when string.IsNullOrEmpty(number) => db.Users,
            _ => throw new ArgumentException("Invalid account type.")
        };
        return await users.SingleOrDefaultAsync(u => u.IsActive && u.IsEmailConfirmed &&
            (string.IsNullOrEmpty(email) || u.Email == email));
    }

    // One outstanding challenge per user. The purpose and stage must both match.
    private async Task SendChallengeAsync(User user, string purpose, string? destination = null)
    {
        var prefix = purpose + ":otp:";
        var use = User.RecoveryUse(purpose);
        if (user.ResendIn(use, Utc) > 0) return;
        var code = GenerateSixDigitCode();
        user.SetPasswordResetCode(prefix + BCrypt.Net.BCrypt.HashPassword(code), Utc.AddMinutes(User.Lifetime(use)));
        await db.SaveChangesAsync();
        try
        {
            if (use == OtpUse.Reset) await emailService.SendPasswordResetCodeAsync(user.Email, user.FullName, code);
            else
            {
                var action = use == OtpUse.Link ? "ربط البريد الجامعي" : "تغيير كلمة المرور";
                await emailService.SendEmailAsync(destination ?? user.Email, "CodeCampus - " + action,
                    $"<div dir='rtl'><p>رمز التحقق لإتمام {action}</p><strong dir='ltr'>{code}</strong><p>صالح لمدة 5 دقائق. لا تشارك الرمز مع أي شخص.</p></div>");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to deliver verification code.");
            user.ClearPasswordResetCode();
            await db.SaveChangesAsync();
            if (purpose != "reset") throw new InvalidOperationException("Unable to send code.");
        }
    }

    private bool Matches(User user, string prefix, string value)
    {
        var hash = user.PasswordResetCodeHash;
        return user.PasswordResetCodeExpiresAt > Utc && hash != null &&
            hash.StartsWith(prefix, StringComparison.Ordinal) && BCrypt.Net.BCrypt.Verify(value, hash[prefix.Length..]);
    }

    private async Task VerifyCodeAsync(User user, string purpose, string code)
    {
        var prefix = purpose + ":otp:";
        var use = User.RecoveryUse(purpose);
        user.RequireVerificationAllowed(use, Utc);
        if (Matches(user, prefix, code))
        {
            user.VerificationSucceeded(use);
            return;
        }
        if (user.PasswordResetCodeHash?.StartsWith(prefix, StringComparison.Ordinal) == true)
        {
            if (user.PasswordResetCodeExpiresAt > Utc)
            {
                user.RecordFailedPasswordResetAttempt(use, Utc);
                await db.SaveChangesAsync();
                user.RequireVerificationAllowed(use, Utc);
                throw WithCooldown(new ArgumentException("Invalid or expired verification code."), user.RecoveryResendAt, user.PasswordResetCodeHash == null, user.PasswordResetFailedAttempts);
            }
        }
        throw WithCooldown(new ArgumentException("Invalid or expired verification code."), user.RecoveryResendAt, true);
    }

    public async Task RequestChangeAsync(int userId)
    {
        var user = await db.Users.SingleAsync(u => u.Id == userId && u.IsActive);
        await SendChallengeAsync(user, "change");
    }

    public async Task<string> VerifyRecoveryAsync(RecoveryCodeDto dto, int? userId)
    {
        var user = userId.HasValue ? await db.Users.SingleOrDefaultAsync(u => u.Id == userId && u.IsActive)
                                   : await LookupAsync(dto);
        if (user == null) throw new ArgumentException("Invalid or expired verification code.");
        var purpose = userId.HasValue ? "change" : "reset";
        await VerifyCodeAsync(user, purpose, dto.Code);
        var ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        user.SetPasswordResetCode(purpose + ":ticket:" + BCrypt.Net.BCrypt.HashPassword(ticket), Utc.AddMinutes(5));
        await db.SaveChangesAsync();
        return ticket;
    }

    private void CheckTicket(User user, string ticket, string purpose)
    {
        if (string.IsNullOrEmpty(ticket) || !Matches(user, purpose + ":ticket:", ticket))
            throw new ArgumentException("Invalid or expired ticket.");
    }

    public async Task LinkAcademicAsync(int userId, LinkAcademicDto dto)
    {
        var student = await db.Students.SingleAsync(s => s.Id == userId && s.IsActive);
        var email = NormalizeAndValidateEmail(dto.Email);
        var number = dto.StudentNumber.Trim();
        ValidateAcademic(email, number);
        if (email == student.Email) throw new ArgumentException("Email is unchanged.");
        await EnsureEmailNotTakenAsync(email);
        if (await db.Students.AnyAsync(s => s.Id != userId && s.StudentNumber == number))
            throw new InvalidOperationException("Student number is already registered.");
        var purpose = "link-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(email + "|" + number)));
        if (dto.Code == null)
        {
            if (string.IsNullOrEmpty(dto.CurrentPassword) || !BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, student.PasswordHash))
                throw new ArgumentException("Current password is incorrect.");
            await SendChallengeAsync(student, purpose, email);
            return;
        }
        await VerifyCodeAsync(student, purpose, dto.Code);
        student.Email = email;
        student.StudentNumber = number;
        student.ClearPasswordResetCode();
        student.ClearTwoFactorCode();
        student.IncrementTokenVersion();
        await db.SaveChangesAsync();
    }
}
