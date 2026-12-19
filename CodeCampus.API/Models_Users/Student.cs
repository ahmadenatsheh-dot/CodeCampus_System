using CodeCampus.API.Roles;

namespace CodeCampus.API.Models
{
    public class Student : User
    {
        private string studentNumber = string.Empty;

        private Student() : base()
        {
            this.Role = UserRole.Student;
        }

        public Student(string fullName, string email, string passwordHash, string studentNumber)
        : base(fullName, email, passwordHash, UserRole.Student)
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
                studentNumber = value.Trim();
            }
        }
        //علاقة الطالب بمحاولات الامتحان
        public ICollection<ExamAttempt> ExamAttempts { get; set; }
        //علاقة الطالب بالتسجيل
        public ICollection<Enrollment> Enrollments { get; set; }
    }
}