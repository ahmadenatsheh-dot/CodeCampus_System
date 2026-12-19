using System.ComponentModel.DataAnnotations.Schema;

namespace CodeCampus.API.Models
{
    public class Enrollment
    {
        private int id;
        private int studentId;
        private int sectionId;
        private DateTime enrolledAt;
        private bool isActive;

        private Enrollment()
        {
        }

        public Enrollment(int studentId, int sectionId, DateTime? enrolledAt = null)
        {
            this.StudentId = studentId;
            this.SectionId = sectionId;
            this.EnrolledAt = enrolledAt ?? DateTime.UtcNow;
            this.isActive = true;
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
            private set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Student ID must be greater than 0.");
                studentId = value;
            }
        }

        public int SectionId
        {
            get { return sectionId; }
            private set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Section ID must be greater than 0.");
                sectionId = value;
            }
        }

        public DateTime EnrolledAt
        {
            get { return enrolledAt; }
            private set
            {
                if (value == default)
                    throw new ArgumentException("Enrolled date cannot be the default value.");
                if (value.Kind != DateTimeKind.Utc)
                    throw new ArgumentException("Enrolled date must be in UTC format.");
                if (value > DateTime.UtcNow.AddMinutes(1))
                    throw new ArgumentException("Enrolled date cannot be in the future.");
                enrolledAt = value;
            }
        }

        public bool IsActive
        {
            get { return isActive; }
            private set { isActive = value; }
        }

       
        public void Drop()
        {
            if (!IsActive)
                return;

            this.isActive = false;
        }

        public void ReActivate()
        {
            if (IsActive)
                return;

            this.isActive = true;
        }
        public void TransferToSection(int newSectionId)
        {
            if (newSectionId <= 0)
                throw new ArgumentOutOfRangeException(nameof(newSectionId), "Section ID must be greater than 0.");

            if (this.sectionId == newSectionId)
                return;

            this.SectionId = newSectionId;
        }
        /*//علاقة التسجيل بالطالب
        [ForeignKey(nameof(StudentId))]
        public Student? Student { get; private set; }*/
        //علاقة التسجيل بالقسم
        [ForeignKey(nameof(SectionId))]
        public Section? Section { get; private set; }
        //علاقة التسجيل بالطالب
        [ForeignKey(nameof(StudentId))]
        public Student? Student { get; private set; }
    }
}