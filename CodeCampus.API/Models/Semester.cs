using CodeCampus.API.Roles;
using System.ComponentModel.DataAnnotations.Schema;

namespace CodeCampus.API.Models
{
    public class Semester
    {
        private int id;
        private SemesterType type;
        private DateTime startDate;
        private DateTime endDate;
        private bool isActive;

      
        

        private Semester(SemesterType type, DateTime startDate, DateTime endDate)
        {
            this.Type = type;
            this.startDate = startDate;
            this.endDate = endDate;
            this.isActive = true;
        }

        // الدالة المسؤولة عن إنشاء الفصل الحالي تلقائياً بناءً على تاريخ اليوم بدون أي مدخلات
        public static Semester Schedule(SemesterType type,DateTime start,DateTime end) => new Semester(type,start,end){IsActive=false};
        public static Semester CreateCurrent()
        {
            DateTime now = DateTime.UtcNow;
            int year = now.Year;
            int month = now.Month;

            if (month >= 9)
            {
                return new Semester(
                    SemesterType.First,
                    new DateTime(year, 9, 1, 0, 0, 0, DateTimeKind.Utc),
                    new DateTime(year + 1, 1, 31, 23, 59, 59, DateTimeKind.Utc)
                );
            }
            if (month == 1)
            {
                return new Semester(
                    SemesterType.First,
                    new DateTime(year - 1, 9, 1, 0, 0, 0, DateTimeKind.Utc),
                    new DateTime(year, 1, 31, 23, 59, 59, DateTimeKind.Utc)
                );
            }

            if (month >= 2 && month <= 6)
            {
                return new Semester(
                    SemesterType.Second,
                    new DateTime(year, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                    new DateTime(year, 6, 30, 23, 59, 59, DateTimeKind.Utc)
                );
            }

            return new Semester(
                SemesterType.Summer,
                new DateTime(year, 7, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(year, 8, 31, 23, 59, 59, DateTimeKind.Utc)
            );
        }

        public int Id
        {
            get { return id; }
            private set
            {
                if (value <= 0)
                    throw new ArgumentException("Semester ID must be greater than 0.");
                id = value;
            }
        }

        public SemesterType Type
        {
            get { return type; }
            private set
            {
                if (!Enum.IsDefined(typeof(SemesterType), value))
                    throw new ArgumentException("Invalid semester type.");
                type = value;
            }
        }

        [NotMapped]
        public string DisplayName => $"{Type} {StartDate.Year}";

        public DateTime StartDate
        {
            get { return startDate; }
            private set
            {
                if (value == default)
                    throw new ArgumentException("Start date cannot be the default value.");
                startDate = value;
            }
        }

        public DateTime EndDate
        {
            get { return endDate; }
            private set
            {
                if (value == default)
                    throw new ArgumentException("End date cannot be the default value.");
                endDate = value;
            }
        }

        public bool IsActive
        {
            get { return isActive; }
            private set { isActive = value; }
        }

        [NotMapped]
        public bool IsCurrentlyOpen => IsActive && DateTime.UtcNow >= StartDate && DateTime.UtcNow <= EndDate;

        public void Activate()
        {
            this.isActive = true;
        }

        public void Deactivate()
        {
            this.isActive = false;
        }
        //علاقة الفصل الدراسي بالشعبة
        public ICollection<Section> Sections { get; set; } = new List<Section>();
    }
}