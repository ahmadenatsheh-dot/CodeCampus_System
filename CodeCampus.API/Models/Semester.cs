namespace CodeCampus.API.Models
{
    public class Semester
    {
        private int id;
        private string semesterName = string.Empty;
        private DateTime startDate;
        private DateTime endDate;
        private bool isActive;

        private Semester()
        {
        }

        public Semester(string semesterName, DateTime startDate, DateTime endDate, bool isActive = true)
        {
            this.SemesterName = semesterName;
            this.SetDates(startDate, endDate);
            this.IsActive = isActive;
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

        public string SemesterName
        {
            get { return semesterName; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Semester name cannot be empty.");
                semesterName = value.Trim();
            }
        }

        public DateTime StartDate
        {
            get { return startDate; }
            set
            {
                if (value == default)
                    throw new ArgumentException("Start date cannot be the default value.");
                if (endDate != default && value >= endDate)
                    throw new ArgumentException("Start date must be before the end date.");
                startDate = value;
            }
        }

        public DateTime EndDate
        {
            get { return endDate; }
            set
            {
                if (value == default)
                    throw new ArgumentException("End date cannot be the default value.");
                if (startDate != default && value <= startDate)
                    throw new ArgumentException("End date must be after the start date.");
                endDate = value;
            }
        }

        public bool IsActive
        {
            get { return isActive; }
            set { isActive = value; }
        }

        public void SetDates(DateTime newStartDate, DateTime newEndDate)
        {
            if (newStartDate == default)
                throw new ArgumentException("Start date cannot be the default value.");
            if (newEndDate == default)
                throw new ArgumentException("End date cannot be the default value.");
            if (newEndDate <= newStartDate)
                throw new ArgumentException("End date must be after the start date.");

            this.startDate = newStartDate;
            this.endDate = newEndDate;
        }
    }
}