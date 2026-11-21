//using MySqlConnector.Logging;

namespace CodeCampus.API.Models
{
    public abstract class User
    {
        private int id;
        private string fullName;
        private string email;
        private DateTime createdAt;
        private bool isActive;
        private UserRole role;


        protected User()
        {  
           
            createdAt = DateTime.UtcNow;
            isActive = true;
            role = UserRole.Student;
       
        }
        protected User( string fullName, string email,
                    DateTime createdAt, bool isActive, UserRole role)
        {
            this.FullName = fullName;
            this.Email = email;
            this.CreatedAt = createdAt;
            this.IsActive = isActive;
            this.Role = role;
        }
     
       
        public int Id
        {
            get { return id; }
            set 
            {
                if(value <= 0)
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

                    fullName = value;
            }
        }
        public string Email
        {
            get { return email; }
            set
            {

                if (string.IsNullOrWhiteSpace(value) || !value.Contains("@") || !value.Contains("."))
                    throw new ArgumentException("Invalid email format.");

                email = value;

            }
        }
        public DateTime CreatedAt
        {
            get { return createdAt; }
            set
            {

              if (value > DateTime.UtcNow.AddMinutes(1))
                 throw new ArgumentException("CreatedAt cannot be in the future.");

                  createdAt = value;
            }
        }
        public bool IsActive
        {
            get { return isActive; }
            set { isActive = value; }
        }
        public UserRole Role
        {
            get { return role; }
           protected set { role = value; }
        }
    }
}
