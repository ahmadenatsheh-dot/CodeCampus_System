namespace CodeCampus.API.Models
{
    public class Exam
    {
        private int id;
        private string title = string.Empty;
        private string ? description;
        private DateTime startTime;
        private DateTime endTime;
        private bool isPublished;
        private bool isPractice;
        private double totalMarks;
        private int durationInMinutes;

        public Exam()
        {
            this.IsPublished = false;
            this.IsPractice = false;
        }
        public Exam(string title, DateTime startTime, DateTime endTime, double totalMarks, int durationInMinutes, string? description = null, bool isPublished = false, bool isPractice = false)
        {
            this.Title = title;
            this.StartTime = startTime;
            this.EndTime = endTime;
            this.TotalMarks = totalMarks;
            this.DurationInMinutes = durationInMinutes;
            this.Description = description;
            this.IsPublished = isPublished;
            this.IsPractice = isPractice;
        }
        public int Id
        {
            get { return id; }
            set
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
        public string? Description
        {
            get { return description; }
            set { description = value?.Trim(); }
        }
        public DateTime StartTime
        {
            get { return startTime; }
            set
            {
                if (endTime != default && value >= endTime)
                    throw new ArgumentException("Start time must be before the end time.");
                startTime = value;
            }
        }       
       
        public DateTime EndTime
        {
            get { return endTime; }
            set
            {
                if (startTime != default && value <= startTime)
                    throw new ArgumentException("End time must be after the start time.");
                endTime = value;
            }
        }
       
        public bool IsPublished
        {
            get { return isPublished; }
            set { isPublished = value; }
        }
        public bool IsPractice
        {
            get { return isPractice; }
            set { isPractice = value; }
        }
        public double TotalMarks
        {
            get { return totalMarks; }
            set
            {
                if (value < 0)
                    throw new ArgumentException("Total marks cannot be negative.");
                totalMarks = value;
            }
        }
        public int DurationInMinutes
        {
            get { return durationInMinutes; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Duration must be a positive integer.");
                durationInMinutes = value;
            }
        }

    }
}
