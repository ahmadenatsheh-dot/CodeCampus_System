using CodeCampus.API.Roles;

namespace CodeCampus.API.Models
{
    public class StudentAnswer
    {
        private int id;
        private string? selectedAnswer;
        private bool? isCorrect;
        private double? earnedMarks;

        private StudentAnswer()
        {
        }

        public StudentAnswer(string? selectedAnswer = null)
        {
            this.SelectedAnswer = selectedAnswer;
        }

        public int Id
        {
            get { return id; }
            private set
            {
                if (value <= 0)
                    throw new ArgumentException("StudentAnswer ID must be greater than 0.");
                id = value;
            }
        }

        public string? SelectedAnswer
        {
            get { return selectedAnswer; }
            private set
            {
                selectedAnswer = string.IsNullOrWhiteSpace(value) ? null : value;
                this.IsCorrect = null;
                this.EarnedMarks = null;
            }
        }

        public bool? IsCorrect
        {
            get { return isCorrect; }
            private set { isCorrect = value; }
        }

        public double? EarnedMarks
        {
            get { return earnedMarks; }
            private set { earnedMarks = value; }
        }

        public void UpdateAnswer(string? newAnswer, ExamAttempt attempt)
        {
            if (attempt == null)
                throw new ArgumentNullException(nameof(attempt));

            if (attempt.IsSubmitted || attempt.IsTimeExpired)
                throw new InvalidOperationException("Cannot modify answer after submission or time expiration.");

            this.SelectedAnswer = newAnswer;
        }

        public void AutoGrade(Question question)
        {
            if (question == null)
                throw new ArgumentNullException(nameof(question));

            if (string.IsNullOrWhiteSpace(this.SelectedAnswer))
            {
                this.IsCorrect = false;
                this.EarnedMarks = 0;
                return;
            }

            if (question.QuestionType == QuestionType.Coding)
            {
                this.IsCorrect = null;
                this.EarnedMarks = null;
                return;
            }

            bool matched = this.SelectedAnswer.Trim()
                .Equals(question.CorrectAnswer.Trim(), StringComparison.OrdinalIgnoreCase);

            this.IsCorrect = matched;
            this.EarnedMarks = matched ? question.Marks : 0;
        }

        public void GradeCodingByAdmin(double marksAwarded, double maxQuestionMarks)
        {
            if (marksAwarded < 0 || marksAwarded > maxQuestionMarks)
                throw new ArgumentException($"Marks must be between 0 and {maxQuestionMarks}.");

            this.EarnedMarks = marksAwarded;
            this.IsCorrect = marksAwarded == maxQuestionMarks;
        }
    }
}