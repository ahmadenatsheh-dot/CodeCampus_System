namespace CodeCampus.API.Models
{
    public class Section
    {
      private int id;
        private int sectionNumber;
        private int? maxCapacity;
        private string joinCode = string.Empty;
        private bool isActive;
        private DateTime createdAt;
        public Section()
        {
            this.CreatedAt = DateTime.UtcNow;
            this.IsActive = true;
            this.JoinCode = GenerateJoinCode().Trim().ToUpper();
        }
        public Section(int sectionNumber, int? maxCapacity = null)
        {
            this.SectionNumber = sectionNumber;
            this.MaxCapacity = maxCapacity;
            this.CreatedAt = DateTime.UtcNow;
            this.IsActive = true;
            this.JoinCode = GenerateJoinCode().Trim().ToUpper();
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
            set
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
            set 
            { 
                if(value > DateTime.UtcNow.AddMinutes(1))
                    throw new ArgumentException("Created date cannot be in the future.");
                createdAt = value; 
            }
        }
        private static string GenerateJoinCode()
        {
            return Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();
        }
    }
}
