using CodeCampus.API.Roles;

namespace CodeCampus.API.Models
{
    public class Student : User
    {
        private string studentNumber = string.Empty;

        public Student() : base()
        {
            this.Role = UserRole.Student;
        }

        public Student(string fullName, string email, string studentNumber, DateTime createdAt, bool isActive = true)
            : base(fullName, email, createdAt, isActive, UserRole.Student)
        {
            this.StudentNumber = studentNumber;
        }

        public string StudentNumber
        {
            get { return studentNumber; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Student number cannot be empty.");
                studentNumber = value.Trim().ToUpper();
            }
        }
    }
}