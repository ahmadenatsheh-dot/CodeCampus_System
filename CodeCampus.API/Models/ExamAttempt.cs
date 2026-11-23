using System.ComponentModel.DataAnnotations.Schema;

namespace CodeCampus.API.Models
{
    public class ExamAttempt
    {
        private int id;
        private int studentId;
        private int examId;
        private int attemptNumber;
        private DateTime startedAt;
        private DateTime expiresAt;
        private DateTime? submittedAt;
        private double? totalScore;
        private bool isSubmitted;
        private int violationCount;
        private int? maxAllowedViolations;

        private ExamAttempt()
        {
        }

        public ExamAttempt(Exam exam, int studentId, int attemptNumber = 1)
        {
            ArgumentNullException.ThrowIfNull(exam);

            if (studentId <= 0)
                throw new ArgumentOutOfRangeException(nameof(studentId), "Student ID must be greater than 0.");

            if (attemptNumber <= 0 || attemptNumber > exam.MaxAttempts)
                throw new InvalidOperationException($"Attempt number must be between 1 and {exam.MaxAttempts}.");

            if (!exam.CanStartNewAttempt)
                throw new InvalidOperationException("Exam is not currently available for a new attempt.");

            DateTime now = DateTime.UtcNow;

            this.ExamId = exam.Id;
            this.StudentId = studentId;
            this.AttemptNumber = attemptNumber;
            this.StartedAt = now;

            DateTime calculatedExpiry = now.AddMinutes(exam.DurationInMinutes);
            this.ExpiresAt = exam.EndTime.HasValue && exam.EndTime.Value < calculatedExpiry
                ? exam.EndTime.Value
                : calculatedExpiry;

            this.IsSubmitted = false;
            this.ViolationCount = 0;
            this.MaxAllowedViolations = exam.MaxAllowedViolations;
        }

        public int Id
        {
            get { return id; }
            private set { id = value; }
        }

        public int StudentId
        {
            get { return studentId; }
            private set { studentId = value; }
        }

        public int ExamId
        {
            get { return examId; }
            private set { examId = value; }
        }

        public int AttemptNumber
        {
            get { return attemptNumber; }
            private set { attemptNumber = value; }
        }

        public DateTime StartedAt
        {
            get { return startedAt; }
            private set
            {
                if (value == default)
                    throw new ArgumentException("StartedAt cannot be the default value.");
                startedAt = value;
            }
        }

        public DateTime ExpiresAt
        {
            get { return expiresAt; }
            private set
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
            private set
            {
                if (value.HasValue && value.Value < startedAt)
                    throw new ArgumentException("SubmittedAt cannot be before StartedAt.");
                submittedAt = value;
            }
        }

        public double? TotalScore
        {
            get { return totalScore; }
            private set
            {
                if (value.HasValue && value.Value < 0)
                    throw new ArgumentException("Total score cannot be negative.");
                totalScore = value;
            }
        }

        public bool IsSubmitted
        {
            get { return isSubmitted; }
            private set { isSubmitted = value; }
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

       

        [NotMapped]
        public bool IsTimeExpired => DateTime.UtcNow > expiresAt;

        [NotMapped]
        public bool IsClosed => IsSubmitted || IsTimeExpired;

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
            if (!this.IsClosed)
                throw new InvalidOperationException("Cannot calculate final score while the attempt is still active.");

            ArgumentNullException.ThrowIfNull(answers);

            this.TotalScore = answers.Sum(a => a.EarnedMarks ?? 0);
        }

        public bool IsFullyGraded(IEnumerable<StudentAnswer> answers)
        {
            return answers != null && answers.Any() && answers.All(a => a.EarnedMarks.HasValue);
        }

        public void RegisterViolation()
        {
            if (this.IsClosed)
                return;

            this.ViolationCount++;

            if (this.MaxAllowedViolations.HasValue && this.ViolationCount > this.MaxAllowedViolations.Value)
            {
                this.Submit(this.TotalScore ?? 0);
            }
        }
        [ForeignKey(nameof(ExamId))]
        public Exam? Exam { get; private set; }
        //علاقة  الاجابات بالتسليم 
        public ICollection<StudentAnswer> StudentAnswers { get; set; }
        //علاقة التسليم بالطالب
        [ForeignKey(nameof(StudentId))]
        public Student? Student { get; private set; }
    }
}