using CodeCampus.API.Roles;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Net.Mail;

namespace CodeCampus.API.Models
{
    public abstract class User
    {
        private int id;
        private string fullName = string.Empty;
        [EmailAddress]
        private string email = string.Empty;
        private DateTime createdAt;
        private bool isActive;
        private UserRole role;

        protected User()
        {
            
        }

        protected User(string fullName, string email, UserRole role)
        {
            this.FullName = fullName;
            this.Email = email;
            this.CreatedAt = DateTime.UtcNow;
            this.IsActive = false;
            this.Role = role;
        }

        public void Activate()
        {
            this.IsActive = true;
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
    }
}