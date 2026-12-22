using System.ComponentModel.DataAnnotations;

namespace CodeCampus.API.DTOs
{
    public record RegisterStudentDto
    {
        [Required(ErrorMessage = "Full name is required.")]
        [MaxLength(100, ErrorMessage = "Full name cannot exceed 100 characters.")]
        public string FullName { get; init; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Please enter a valid email address.")]
        [MaxLength(150, ErrorMessage = "Email cannot exceed 150 characters.")]
        public string Email { get; init; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters long.")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).+$",
            ErrorMessage = "Password must contain uppercase, lowercase, a number, and a special character.")]
        public string Password { get; init; } = string.Empty;

        // اختياري للطالب
        [MaxLength(50, ErrorMessage = "Student number cannot exceed 50 characters.")]
        public string? StudentNumber { get; init; }
    }

    public record RegisterInstructorDto
    {
        [MaxLength(32)]
        public string? EmployeeNumber { get; init; }
        [Required(ErrorMessage = "Full name is required.")]
        [MaxLength(100, ErrorMessage = "Full name cannot exceed 100 characters.")]
        public string FullName { get; init; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Please enter a valid email address.")]
        [MaxLength(150, ErrorMessage = "Email cannot exceed 150 characters.")]
        public string Email { get; init; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters long.")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).+$",
            ErrorMessage = "Password must contain uppercase, lowercase, a number, and a special character.")]
        public string Password { get; init; } = string.Empty;
    }

    public record RegisterAdminDto
    {
        [Required(ErrorMessage = "Full name is required.")]
        [MaxLength(100, ErrorMessage = "Full name cannot exceed 100 characters.")]
        public string FullName { get; init; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Please enter a valid email address.")]
        [MaxLength(150, ErrorMessage = "Email cannot exceed 150 characters.")]
        public string Email { get; init; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters long.")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).+$",
            ErrorMessage = "Password must contain uppercase, lowercase, a number, and a special character.")]
        public string Password { get; init; } = string.Empty;
    }

    public record ConfirmEmailDto
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; init; } = string.Empty;

        [Required(ErrorMessage = "Verification code is required.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Code must be 6 digits.")]
        public string Code { get; init; } = string.Empty;
    }

    public record ResendVerificationDto
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; init; } = string.Empty;
    }

    public record LoginDto
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; init; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        public string Password { get; init; } = string.Empty;
    }

    public record VerifyTwoFactorDto
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; init; } = string.Empty;

        [Required(ErrorMessage = "2FA code is required.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Code must be 6 digits.")]
        public string Code { get; init; } = string.Empty;
    }

    public record AuthMessageResponseDto
    {
        public string Message { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;

        public bool RequiresTwoFactor { get; init; }
    }

    public record AuthResponseDto
    {
        public string Token { get; init; } = string.Empty;
        public string FullName { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string Role { get; init; } = string.Empty;
    }

    public record ForgotPasswordDto
    {
        [MaxLength(150), EmailAddress] public string? Email { get; init; }
        [MaxLength(50)] public string? Number { get; init; }
        [RegularExpression("^(Student|Instructor|Admin)$")] public string? Role { get; init; }
    }
    public record RecoveryCodeDto : ForgotPasswordDto
    {
        [Required, RegularExpression("^[0-9]{6}$")] public string Code { get; init; } = "";
    }
    public record ResetPasswordDto : ForgotPasswordDto
    {
        [Required, RegularExpression("^[A-F0-9]{64}$")] public string Ticket { get; init; } = "";

        [Required(ErrorMessage = "New password is required.")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters long.")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).+$",
            ErrorMessage = "Password must contain uppercase, lowercase, a number, and a special character.")]
        public string NewPassword { get; init; } = string.Empty;

        [Required(ErrorMessage = "Password confirmation is required.")]
        [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; init; } = string.Empty;
    }

    public record ChangePasswordDto
    {
        [Required, RegularExpression("^[A-F0-9]{64}$")] public string Ticket { get; init; } = "";
        // UserId يُقرأ تلقائياً من الـ JWT Token ولا يُقبل من المستخدم
        [Required(ErrorMessage = "Current password is required.")]
        public string CurrentPassword { get; init; } = string.Empty;

        [Required(ErrorMessage = "New password is required.")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters long.")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).+$",
            ErrorMessage = "Password must contain uppercase, lowercase, a number, and a special character.")]
        public string NewPassword { get; init; } = string.Empty;

        [Required(ErrorMessage = "Password confirmation is required.")]
        [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
        public string ConfirmNewPassword { get; init; } = string.Empty;
    }

    public record CurrentUserDto
    {
        public string? EmployeeNumber { get; init; }
        public string FullName { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string Role { get; init; } = string.Empty;
        public bool IsActive { get; init; }
        public bool IsEmailConfirmed { get; init; }
        public DateTime CreatedAt { get; init; }
        public string? StudentNumber { get; init; }
    }
}
namespace CodeCampus.API.DTOs
{
    public record EmployeeNumberDto
    {
        [MaxLength(32)] public string? EmployeeNumber { get; init; }
    }
    public record LinkAcademicDto
    {
        [Required, EmailAddress, MaxLength(150)] public string Email { get; init; } = "";
        [Required, MaxLength(50)] public string StudentNumber { get; init; } = "";
        [RegularExpression("^[0-9]{6}$"), MaxLength(6)] public string? Code { get; init; }
        public string? CurrentPassword { get; init; }
    }
    public record SetStudentNumberDto
    {
        [Required]
        [MaxLength(50)]
        public string StudentNumber { get; init; } = string.Empty;
    }
}
