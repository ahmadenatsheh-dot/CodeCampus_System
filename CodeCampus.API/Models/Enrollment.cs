namespace CodeCampus.API.Models
{
    public class Enrollment
    {
        private int id;
        private int studentId;
        private int sectionId;
        private DateTime enrolledAt;
        private bool isActive;
        public Enrollment()
        {
            this.EnrolledAt = DateTime.UtcNow;
            this.IsActive = true;
        }
        public Enrollment(int studentId, int sectionId, DateTime enrolledAt, bool isActive = true)
        {
            this.StudentId = studentId;
            this.SectionId = sectionId;
            this.EnrolledAt = enrolledAt;
            this.IsActive = isActive;
        }
        public int Id
        {
            get { return id; }
           private set
            {
                if (value <= 0)
                    throw new ArgumentException("Enrollment ID must be greater than 0.");
                id = value;
            }
        }
        public int StudentId
        {
            get { return studentId; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Student ID must be greater than 0.");
                studentId = value;
            }
        }
        public int SectionId
        {
            get { return sectionId; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Section ID must be greater than 0.");
                sectionId = value;
            }
        }
        public DateTime EnrolledAt
        {
            get { return enrolledAt; }
            set
            { 
                if(value > DateTime.UtcNow.AddMinutes(1))
                    throw new ArgumentException("Enrolled date cannot be in the future.");
                enrolledAt = value; 
            }
        }
        public bool IsActive
        {
            get { return isActive; }
            set { isActive = value; }
        }
    }
}
