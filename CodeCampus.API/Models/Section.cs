using System.ComponentModel.DataAnnotations.Schema;
using System.Security.Cryptography;
using CodeCampus.API.Models_Users;

namespace CodeCampus.API.Models
{
    public class Section
    {
        [System.ComponentModel.DataAnnotations.MaxLength(100)]
        public string? DisplayName { get; set; }
        private int id;
        private int courseId;
        private int semesterId;
        private int instructorId;
        private int sectionNumber;
        private int? maxCapacity;
        private string joinCode = string.Empty;
        private bool isActive;
        private DateTime createdAt;

        private Section()
        {
        }

        public Section(int courseId, int semesterId, int instructorId, int sectionNumber, int? maxCapacity = null)
        {
            this.CourseId = courseId;
            this.SemesterId = semesterId;
            this.InstructorId = instructorId;
            this.SectionNumber = sectionNumber;
            this.MaxCapacity = maxCapacity;
            this.CreatedAt = DateTime.UtcNow;
            this.IsActive = true;
            this.RegenerateJoinCode();
        }

        public int InstructorId
        {
            get { return instructorId; }
            set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Instructor ID must be greater than 0.");
                instructorId = value;
            }
        }
        public int CourseId
        {
            get { return courseId; }
            set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Course ID must be greater than 0.");
                courseId = value;
            }
        }
        public int SemesterId
        {
            get { return semesterId; }
            set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Semester ID must be greater than 0.");
                semesterId = value;
            }
        }
        public int Id
        {
            get { return id; }
            private set
            {
                if (value <= 0)
                    throw new ArgumentException("Section ID must be greater than 0.");
                id = value;
            }
        }

        public int SectionNumber
        {
            get { return sectionNumber; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Section number must be greater than 0.");
                sectionNumber = value;
            }
        }

        public int? MaxCapacity
        {
            get { return maxCapacity; }
            set
            {
                if (value.HasValue && value <= 0)
                    throw new ArgumentException("Max capacity must be greater than 0.");
                maxCapacity = value;
            }
        }

        public string JoinCode
        {
            get { return joinCode; }
            private set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Join code cannot be empty.");
                joinCode = value.Trim().ToUpper();
            }
        }

        public bool IsActive
        {
            get { return isActive; }
            set { isActive = value; }
        }

        public DateTime CreatedAt
        {
            get { return createdAt; }
            private set
            {
                if (value > DateTime.UtcNow.AddMinutes(1))
                    throw new ArgumentException("Created date cannot be in the future.");
                createdAt = value;
            }
        }

        public void RegenerateJoinCode()
        {
            this.JoinCode = GenerateJoinCode();
        }

        private static string GenerateJoinCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            return string.Create(8, chars, (span, alphabet) =>
            {
                for (int i = 0; i < span.Length; i++)
                    span[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
            });
        }
        //علاقة الشعبة بالتسجيل
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        //علاقة الشعبة بالكورس
        [ForeignKey(nameof(CourseId))]
        public Course? Course { get; private set; }
        //علاقة الشعبة بالفصل الدراسي
        [ForeignKey(nameof(SemesterId))]
        public Semester? Semester { get; private set; }
        //علاقة الشعبة بالامتحانات
        public ICollection<Exam> Exams { get; set; } = new List<Exam>();

        [ForeignKey(nameof(InstructorId))]
        public User? Instructor { get; private set; }
    }
}