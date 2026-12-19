using CodeCampus.API.Roles;

namespace CodeCampus.API.Models
{
    public class Student : User
    {
        private string? studentNumber;

        private Student() : base()
        {
            this.Role = UserRole.Student;
        }

        public Student(string fullName, string email, string passwordHash, string? studentNumber = null)
            : base(fullName, email, passwordHash, UserRole.Student)
        {
            this.StudentNumber = studentNumber;
        }

        public string? StudentNumber
        {
            get { return studentNumber; }
            set
            {
                studentNumber = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            }
        }

        // علاقة الطالب بمحاولات الامتحان
        public ICollection<ExamAttempt> ExamAttempts { get; set; } = new List<ExamAttempt>();

        // علاقة الطالب بالتسجيل
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    }
}