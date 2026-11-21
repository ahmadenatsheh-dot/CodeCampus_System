namespace CodeCampus.API.Models
{
    public class Course
    {
        private int id;
        private string courseName = string.Empty;
        private string courseCode = string.Empty;
        private string? courseDescription;
        private string semester = string.Empty;
        private string joinCode = string.Empty;
        private bool isActive;
        private DateTime createdAt;

       
        public Course()
        {
            createdAt = DateTime.UtcNow;
            isActive = true;
            joinCode = GenerateJoinCode();
        }

        
        public Course(string courseName, string courseCode, string semester, string? courseDescription = null)
        {
            this.CourseName = courseName;
            this.CourseCode = courseCode;
            this.Semester = semester;
            this.CourseDescription = courseDescription;
            this.CreatedAt = DateTime.UtcNow;
            this.IsActive = true;
            this.JoinCode = GenerateJoinCode();
        }

        public int Id
        {
            get { return id; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Course ID must be greater than 0.");
                id = value;
            }
        }

        public string CourseName
        {
            get { return courseName; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Course name cannot be empty.");
                courseName = value.Trim();
            }
        }

        public string CourseCode
        {
            get { return courseCode; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Course code cannot be empty.");
                courseCode = value.Trim().ToUpper();
            }
        }

        public string Semester
        {
            get { return semester; } 
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Semester cannot be empty.");
                semester = value.Trim(); 
            }
        }

        public string JoinCode
        {
            get { return joinCode; }
            private set { joinCode = value; } 
        }

        public string? CourseDescription
        {
            get { return courseDescription; }
            set { courseDescription = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
        }

        public bool IsActive
        {
            get { return isActive; }
            set { isActive = value; }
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

      
        private static string GenerateJoinCode()
        {
            return Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();
        }
    }
}