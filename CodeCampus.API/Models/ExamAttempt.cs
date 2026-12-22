using System.ComponentModel.DataAnnotations.Schema;
using CodeCampus.API.Roles;

namespace CodeCampus.API.Models
{
    public class ExamAttempt
{
        public int? OriginSection {get;set;}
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
        private int screenshotViolations;
        private int copyPasteViolations;
        private int tabExitViolations;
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

            // EndTime is the final permitted moment to START the exam, not an attempt deadline.
            // Once the student starts, they receive the full configured duration.
            this.ExpiresAt = now.AddMinutes(exam.DurationInMinutes);

            this.IsSubmitted = false;
            this.ViolationCount = 0;
            this.ScreenshotViolations = 0;
            this.CopyPasteViolations = 0;
            this.TabExitViolations = 0;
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

        public int ScreenshotViolations
        {
            get { return screenshotViolations; }
            private set { screenshotViolations = value; }
        }

        public int CopyPasteViolations
        {
            get { return copyPasteViolations; }
            private set { copyPasteViolations = value; }
        }

        public int TabExitViolations
        {
            get { return tabExitViolations; }
            private set { tabExitViolations = value; }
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
        public bool IsTimeExpired => DateTime.UtcNow >= expiresAt;

        [NotMapped]
        public bool IsClosed => IsSubmitted || IsTimeExpired;

        public void Submit(double finalScore)
        {
            if (this.IsSubmitted)
                throw new InvalidOperationException("Exam attempt has already been submitted.");

            this.TotalScore = finalScore;
            var submitted = DateTime.UtcNow;
            this.SubmittedAt = submitted > ExpiresAt ? ExpiresAt : submitted;
            this.IsSubmitted = true;
        }

        public bool ManuallyAdjusted { get; private set; }
        public void AwaitGrading(){if(!IsSubmitted)throw new InvalidOperationException("Submission required.");TotalScore=null;}
        public void AdjustScore(double score, double max)
        {
            if (!IsSubmitted || !double.IsFinite(score) || score < 0 || score > max)
                throw new ArgumentException("Invalid score.");
            TotalScore = score;
            ManuallyAdjusted = true;
        }

        public void RecalculateTotalScore(IEnumerable<StudentAnswer> answers)
        {
            if (!this.IsClosed)
                throw new InvalidOperationException("Cannot calculate final score while the attempt is still active.");

            ArgumentNullException.ThrowIfNull(answers);

            ManuallyAdjusted = false;
            this.TotalScore = answers.Any(a=>a.EarnedMarks==null)?null:answers.Sum(a => a.EarnedMarks ?? 0);
        }

        public bool IsFullyGraded(IEnumerable<StudentAnswer> answers)
        {
            return answers != null && answers.Any() && answers.All(a => a.EarnedMarks.HasValue);
        }

        public void RegisterViolation(ViolationType type)
        {
            if (this.IsClosed)
                return;

            if (!Enum.IsDefined(typeof(ViolationType), type))
                throw new ArgumentException("Invalid violation type.", nameof(type));

            switch (type)
            {
                case ViolationType.Screenshot:
                    this.ScreenshotViolations++;
                    break;
                case ViolationType.CopyPaste:
                    this.CopyPasteViolations++;
                    break;
                case ViolationType.TabExit:
                    this.TabExitViolations++;
                    break;
            }

            this.ViolationCount++;

            if (this.MaxAllowedViolations.HasValue && this.ViolationCount > this.MaxAllowedViolations.Value)
            {
                this.Submit(this.TotalScore ?? 0);
            }
        }

        [ForeignKey(nameof(ExamId))]
        public Exam? Exam { get; private set; }
        //علاقة  الاجابات بالتسليم 
        public ICollection<StudentAnswer> StudentAnswers { get; set; } = new List<StudentAnswer>();
        //علاقة التسليم بالطالب
        [ForeignKey(nameof(StudentId))]
        public Student? Student { get; private set; }
    }
}