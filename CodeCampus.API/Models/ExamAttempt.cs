namespace CodeCampus.API.Models
{
    public class ExamAttempt
    {
        private int id;
        private DateTime startedAt;
        private DateTime expiresAt;
        private DateTime? submittedAt;
        private double? totalScore;
        private bool isSubmitted;
        private int violationCount;
        private int? maxAllowedViolations;

        public ExamAttempt()
        {
            this.startedAt = DateTime.UtcNow;
            this.isSubmitted = false;
            this.violationCount = 0;
        }

        public ExamAttempt(Exam exam)
        {
            if (exam == null)
                throw new ArgumentNullException(nameof(exam));

            DateTime now = DateTime.UtcNow;

            if (now < exam.StartTime)
                throw new InvalidOperationException("Exam has not started yet.");

            if (now > exam.EndTime)
                throw new InvalidOperationException("Exam window has already closed.");

            this.StartedAt = now;
            DateTime calculatedExpiry = now.AddMinutes(exam.DurationInMinutes);

            this.ExpiresAt = calculatedExpiry < exam.EndTime ? calculatedExpiry : exam.EndTime;
            this.IsSubmitted = false;
            this.ViolationCount = 0;
            this.MaxAllowedViolations = exam.MaxAllowedViolations;
        }

        public int Id
        {
            get { return id; }
           private set
            {
                if (value <= 0)
                    throw new ArgumentException("ExamAttempt ID must be greater than 0.");
                id = value;
            }
        }

        public DateTime StartedAt
        {
            get { return startedAt; }
            set
            {
                if (value == default)
                    throw new ArgumentException("StartedAt cannot be the default value.");
                startedAt = value;
            }
        }

        public DateTime ExpiresAt
        {
            get { return expiresAt; }
            set
            {
                if (value == default)
                    throw new ArgumentException("ExpiresAt cannot be the default value.");
                if (value <= startedAt)
                    throw new ArgumentException("ExpiresAt must be after StartedAt.");
                expiresAt = value;
            }
        }

        public DateTime? SubmittedAt
        {
            get { return submittedAt; }
            set
            {
                if (value != null && value <= startedAt)
                    throw new ArgumentException("SubmittedAt must be after StartedAt.");
                submittedAt = value;
            }
        }

        public double? TotalScore
        {
            get { return totalScore; }
            set
            {
                if (value.HasValue && value.Value < 0)
                    throw new ArgumentException("Total score cannot be negative.");
                totalScore = value;
            }
        }

        public bool IsSubmitted
        {
            get { return isSubmitted; }
            set { isSubmitted = value; }
        }

        public int ViolationCount
        {
            get { return violationCount; }
            private set { violationCount = value; }
        }

        public int? MaxAllowedViolations
        {
            get { return maxAllowedViolations; }
            private set
            {
                if (value.HasValue && value.Value < 0)
                    throw new ArgumentException("Max allowed violations cannot be negative.");
                maxAllowedViolations = value;
            }
        }

        public bool IsTimeExpired => DateTime.UtcNow > expiresAt;

        public void Submit(double finalScore)
        {
            if (this.IsSubmitted)
                throw new InvalidOperationException("Exam attempt has already been submitted.");

            this.TotalScore = finalScore;
            this.SubmittedAt = DateTime.UtcNow;
            this.IsSubmitted = true;
        }

        public void RecalculateTotalScore(IEnumerable<StudentAnswer> answers)
        {
            if (!this.IsSubmitted)
                throw new InvalidOperationException("Cannot calculate final score before exam submission.");

            if (answers == null)
                throw new ArgumentNullException(nameof(answers));

            this.TotalScore = answers.Sum(a => a.EarnedMarks ?? 0);
        }

        public bool IsFullyGraded(IEnumerable<StudentAnswer> answers)
        {
            return answers != null && answers.All(a => a.EarnedMarks.HasValue);
        }

        public void RegisterViolation()
        {
            if (this.IsSubmitted)
                return;

            this.ViolationCount++;

            if (this.MaxAllowedViolations.HasValue && this.ViolationCount > this.MaxAllowedViolations.Value)
            {
                this.Submit(this.TotalScore ?? 0);
            }
        }
    }
}