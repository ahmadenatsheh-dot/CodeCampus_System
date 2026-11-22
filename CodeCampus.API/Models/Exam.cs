namespace CodeCampus.API.Models
{
    public class Exam
    {
        private int id;
        private string title = string.Empty;
        private int durationInMinutes;
        private DateTime startTime;
        private DateTime endTime;
        private int? maxAllowedViolations;

        private Exam()
        {
        }

        public Exam(string title, int durationInMinutes, DateTime startTime, DateTime endTime, int? maxAllowedViolations = null)
        {
            this.Title = title;
            this.DurationInMinutes = durationInMinutes;
            this.SetSchedule(startTime, endTime);
            this.MaxAllowedViolations = maxAllowedViolations;
        }

        public int Id
        {
            get { return id; }
            private set
            {
                if (value <= 0)
                    throw new ArgumentException("Exam ID must be greater than 0.");
                id = value;
            }
        }

        public string Title
        {
            get { return title; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Exam title cannot be empty.");
                title = value.Trim();
            }
        }

        public int DurationInMinutes
        {
            get { return durationInMinutes; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Duration must be greater than 0 minutes.");
                durationInMinutes = value;
            }
        }

        public DateTime StartTime
        {
            get { return startTime; }
            set
            {
                if (value == default)
                    throw new ArgumentException("StartTime cannot be the default value.");
                if (endTime != default && value >= endTime)
                    throw new ArgumentException("StartTime must be before EndTime.");
                startTime = value;
            }
        }

        public DateTime EndTime
        {
            get { return endTime; }
            set
            {
                if (value == default)
                    throw new ArgumentException("EndTime cannot be the default value.");
                if (startTime != default && value <= startTime)
                    throw new ArgumentException("EndTime must be after StartTime.");
                endTime = value;
            }
        }

        public int? MaxAllowedViolations
        {
            get { return maxAllowedViolations; }
            set
            {
                if (value.HasValue && value.Value < 0)
                    throw new ArgumentException("Max allowed violations cannot be negative.");
                maxAllowedViolations = value;
            }
        }

        public void SetSchedule(DateTime newStartTime, DateTime newEndTime)
        {
            if (newStartTime == default)
                throw new ArgumentException("StartTime cannot be the default value.");
            if (newEndTime == default)
                throw new ArgumentException("EndTime cannot be the default value.");
            if (newEndTime <= newStartTime)
                throw new ArgumentException("EndTime must be after StartTime.");

            this.startTime = newStartTime;
            this.endTime = newEndTime;
        }

        public bool IsNotStartedYet => DateTime.UtcNow < StartTime;
        public bool IsClosed => DateTime.UtcNow > EndTime;
        public bool IsAvailableNow => DateTime.UtcNow >= StartTime && DateTime.UtcNow <= EndTime;
    }
}