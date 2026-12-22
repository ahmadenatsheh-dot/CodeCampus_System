using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;
using System.Net.Mail;
using CodeCampus.API.Roles;

namespace CodeCampus.API.Models
{
    public abstract partial class User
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
            this.TokenVersion = 1;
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
                fullName = value.Trim();
            }
        }

        public string Email
        {
            get { return email; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Email cannot be empty.");

                string trimmedEmail = value.Trim().ToLowerInvariant();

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

        public bool Suspended { get; private set; }
        public DateTime? SuspendedUntil { get; private set; }
        [NotMapped] public bool IsSuspended => Suspended && (SuspendedUntil == null || SuspendedUntil > DateTime.UtcNow);

        internal void ExpireSuspension() { Suspended=false; SuspendedUntil=null; }
        public void SetSuspension(bool blocked, DateTime? until)
        {
            Suspended = blocked;
            SuspendedUntil = blocked ? until : null;
            IncrementTokenVersion();
            ClearTwoFactorCode();
            ClearPasswordResetCode();
        }

        // JWT Revocation
        public int TokenVersion { get; private set; } = 1;

        // Email Confirmation
        public bool IsEmailConfirmed { get; private set; }
        public string? EmailVerificationCodeHash { get; private set; }
        public DateTime? EmailVerificationCodeExpiresAt { get; private set; }
        [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
        public int EmailVerificationFailedAttempts { get; private set; }

        // Two-Factor Authentication (2FA)
        public bool TwoFactorEnabled { get; private set; } = true;
        public string? TwoFactorCodeHash { get; private set; }
        public DateTime? TwoFactorCodeExpiresAt { get; private set; }

        // Password Reset
        public string? PasswordResetCodeHash { get; private set; }
        public DateTime? PasswordResetCodeExpiresAt { get; private set; }
        [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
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

        public void IncrementTokenVersion() => TokenVersion++;

        public void Activate() => this.IsActive = true;

        public void Deactivate()
        {
            this.IsActive = false;
            this.IncrementTokenVersion();
        }

        [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
        public DateTime? EmailResendAt { get; private set; }
        [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
        public DateTime? RecoveryResendAt { get; private set; }
        [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
        public DateTime? TwoFactorResendAt { get; private set; }
        [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
        public int TwoFactorErrors { get; private set; }

        public void RecordWrongTwoFactorCode(DateTime now)
        {
            if (++TwoFactorErrors >= 3) TwoFactorCodeHash = null;
            CountFailure(OtpUse.Login, now);
        }

        public void SetEmailVerificationCode(string codeHash, DateTime expiresAt)
        {
            EmailResendAt = Issue(OtpUse.Activation, expiresAt);
            this.EmailVerificationCodeHash = codeHash;
            this.EmailVerificationCodeExpiresAt = expiresAt;
            this.EmailVerificationFailedAttempts = 0;
        }

        public void RecordFailedEmailVerificationAttempt(DateTime now)
        {
            if (++EmailVerificationFailedAttempts >= 3) EmailVerificationCodeHash = null;
            CountFailure(OtpUse.Activation, now);
        }

        public void ClearEmailVerificationCode()
        {
            EmailResendAt = null;
            this.EmailVerificationCodeHash = null;
            this.EmailVerificationCodeExpiresAt = null;
            this.EmailVerificationFailedAttempts = 0;
        }

        public void ConfirmEmail()
        {
            VerificationSucceeded(OtpUse.Activation);
            this.IsEmailConfirmed = true;
            this.IsActive = true;
            this.ClearEmailVerificationCode();
        }

        public void SetTwoFactorCode(string codeHash, DateTime expiresAt)
        {
            TwoFactorResendAt = Issue(OtpUse.Login, expiresAt);
            TwoFactorErrors = 0;
            this.TwoFactorCodeHash = codeHash;
            this.TwoFactorCodeExpiresAt = expiresAt;
        }

        public void ClearTwoFactorCode()
        {
            TwoFactorResendAt = null;
            TwoFactorErrors = 0;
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
                this.ClearTwoFactorCode();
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

            RecoveryResendAt = codeHash.Contains(":otp:", StringComparison.Ordinal)
                ? Issue(RecoveryUse(codeHash), expiresAt) : null;
            PasswordResetCodeHash = codeHash;
            PasswordResetCodeExpiresAt = expiresAt;
            PasswordResetFailedAttempts = 0;
        }

        public static OtpUse RecoveryUse(string purpose) =>
            purpose.StartsWith("link-", StringComparison.Ordinal) ? OtpUse.Link :
            purpose.StartsWith("change", StringComparison.Ordinal) ? OtpUse.Change : OtpUse.Reset;

        public void RecordFailedPasswordResetAttempt(OtpUse use, DateTime now)
        {
            if (++PasswordResetFailedAttempts >= 3) PasswordResetCodeHash = null;
            CountFailure(use, now);
        }

        public void ClearPasswordResetCode()
        {
            RecoveryResendAt = null;
            PasswordResetCodeHash = null;
            PasswordResetCodeExpiresAt = null;
            PasswordResetFailedAttempts = 0;
        }
    }
}