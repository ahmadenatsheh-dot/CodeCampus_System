namespace CodeCampus.API.Models
{
    public class Course
    {
        public int? InstructorId { get; set; }
        public User? Owner { get; set; }
        public ICollection<User> TeachingTeam { get; set; } = new List<User>();
        private int id;
        private string courseName = string.Empty;
        private string courseCode = string.Empty;
        private string? courseDescription;
        private bool isActive;
        private DateTime createdAt;

        private Course()
        {
        }

        public Course(string courseName, string courseCode, string? courseDescription = null)
        {
            this.CourseName = courseName;
            this.CourseCode = courseCode;
            this.CourseDescription = courseDescription;
            this.CreatedAt = DateTime.UtcNow;
            this.isActive = true;
        }

        public int Id
        {
            get { return id; }
            private set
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

                string trimmed = value.Trim();
                if (!trimmed.All(char.IsDigit))
                    throw new ArgumentException("Course code must contain numbers only.");

                courseCode = trimmed;
            }
        }

        public string? CourseDescription
        {
            get { return courseDescription; }
            set { courseDescription = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
        }

        public bool IsActive
        {
            get { return isActive; }
            private set { isActive = value; }
        }

        public DateTime CreatedAt
        {
            get { return createdAt; }
            private set
            {
                if (value == default)
                    throw new ArgumentException("CreatedAt cannot be the default value.");
                if (value.Kind != DateTimeKind.Utc)
                    throw new ArgumentException("CreatedAt must be in UTC format.");
                if (value > DateTime.UtcNow.AddMinutes(1))
                    throw new ArgumentException("CreatedAt cannot be in the future.");
                createdAt = value;
            }
        }


        public void Activate()
        {
            if (IsActive)
                return;

            this.isActive = true;
        }

        public void Deactivate()
        {
            if (!IsActive)
                return;

            this.isActive = false;
        }
        //علاقة الكورس بالقسم
        public ICollection<Section> Sections { get; set; } = new List<Section>();
    }
}