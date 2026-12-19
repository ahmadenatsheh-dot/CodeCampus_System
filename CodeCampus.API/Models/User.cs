using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;
using System.Net.Mail;
using CodeCampus.API.Roles;

namespace CodeCampus.API.Models
{
    public abstract class User
    {
        private int id;
        private string fullName = string.Empty;
        private string email = string.Empty;
        private DateTime createdAt;
        private bool isActive;
        private UserRole role;
        private string passwordHash = string.Empty;

        protected User()
        {
        }

        protected User(string fullName, string email, string passwordHash, UserRole role)
        {
            this.FullName = fullName;
            this.Email = email;
            this.SetPasswordHash(passwordHash);
            this.CreatedAt = DateTime.UtcNow;
            this.IsActive = false;
            this.IsEmailConfirmed = false;
            this.TwoFactorEnabled = true;
            this.Role = role;
        }

        public int Id
        {
            get { return id; }
            private set
            {
                if (value <= 0)
                    throw new ArgumentException("Id must be greater than 0.");
                id = value;
            }
        }

        public string FullName
        {
            get { return fullName; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Full name cannot be empty.");
                string cleanName = value.Trim().ToLower();
                fullName = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(cleanName);
            }
        }

        public string Email
        {
            get { return email; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Email cannot be empty.");

                string trimmedEmail = value.Trim().ToLower();

                if (!MailAddress.TryCreate(trimmedEmail, out _) || !trimmedEmail.Contains('.'))
                    throw new ArgumentException("Invalid email format.");

                email = trimmedEmail;
            }
        }

        public string PasswordHash
        {
            get { return passwordHash; }
            private set { passwordHash = value; }
        }

        public DateTime CreatedAt
        {
            get { return createdAt; }
            private set
            {
                if (value > DateTime.UtcNow.AddMinutes(1))
                    throw new ArgumentException("CreatedAt cannot be in the future.");
                createdAt = value;
            }
        }

        public bool IsActive
        {
            get { return isActive; }
            private set { isActive = value; }
        }

        public UserRole Role
        {
            get { return role; }
            protected set { role = value; }
        }

        // Email Confirmation
        public bool IsEmailConfirmed { get; private set; }
        public string? EmailVerificationCodeHash { get; private set; }
        public DateTime? EmailVerificationCodeExpiresAt { get; private set; }

        // Two-Factor Authentication (2FA)
        public bool TwoFactorEnabled { get; private set; } = true;
        public string? TwoFactorCodeHash { get; private set; }
        public DateTime? TwoFactorCodeExpiresAt { get; private set; }

        // Password Reset
        public string? PasswordResetCodeHash { get; private set; }
        public DateTime? PasswordResetCodeExpiresAt { get; private set; }
        public int PasswordResetFailedAttempts { get; private set; }

        // Brute-force Lockout Protection
        public int FailedLoginAttempts { get; private set; }
        public DateTime? LockoutEnd { get; private set; }

        [NotMapped]
        public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd.Value > DateTime.UtcNow;

        public void SetPasswordHash(string newPasswordHash)
        {
            if (string.IsNullOrWhiteSpace(newPasswordHash))
                throw new ArgumentException("Password hash cannot be empty.", nameof(newPasswordHash));

            PasswordHash = newPasswordHash;
        }

        public void Activate() => this.IsActive = true;
        public void Deactivate() => this.IsActive = false;

        public void SetEmailVerificationCode(string codeHash, DateTime expiresAt)
        {
            this.EmailVerificationCodeHash = codeHash;
            this.EmailVerificationCodeExpiresAt = expiresAt;
        }

        public void ConfirmEmail()
        {
            this.IsEmailConfirmed = true;
            this.IsActive = true;
            this.EmailVerificationCodeHash = null;
            this.EmailVerificationCodeExpiresAt = null;
        }

        public void SetTwoFactorCode(string codeHash, DateTime expiresAt)
        {
            this.TwoFactorCodeHash = codeHash;
            this.TwoFactorCodeExpiresAt = expiresAt;
        }

        public void ClearTwoFactorCode()
        {
            this.TwoFactorCodeHash = null;
            this.TwoFactorCodeExpiresAt = null;
        }

        public void RecordFailedLogin(int maxAttempts = 5, int lockoutMinutes = 15)
        {
            this.FailedLoginAttempts++;
            if (this.FailedLoginAttempts >= maxAttempts)
            {
                this.LockoutEnd = DateTime.UtcNow.AddMinutes(lockoutMinutes);
                this.FailedLoginAttempts = 0;
            }
        }

        public void ResetFailedLoginAttempts()
        {
            this.FailedLoginAttempts = 0;
            this.LockoutEnd = null;
        }

        public void SetPasswordResetCode(string codeHash, DateTime expiresAt)
        {
            if (string.IsNullOrWhiteSpace(codeHash))
                throw new ArgumentException("Password reset code hash cannot be empty.", nameof(codeHash));

            PasswordResetCodeHash = codeHash;
            PasswordResetCodeExpiresAt = expiresAt;
            PasswordResetFailedAttempts = 0;
        }

        public void RecordFailedPasswordResetAttempt(int maxAttempts = 5)
        {
            PasswordResetFailedAttempts++;
            if (PasswordResetFailedAttempts >= maxAttempts)
            {
                ClearPasswordResetCode();
            }
        }

        public void ClearPasswordResetCode()
        {
            PasswordResetCodeHash = null;
            PasswordResetCodeExpiresAt = null;
            PasswordResetFailedAttempts = 0;
        }
    }
}