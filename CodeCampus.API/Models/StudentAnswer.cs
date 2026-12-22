using CodeCampus.API.Roles;
using System.ComponentModel.DataAnnotations.Schema;

namespace CodeCampus.API.Models
{
    public class StudentAnswer
    {
        private int id;
        private int examAttemptId;
        private int questionId;
        private string? selectedAnswer;
        private bool? isCorrect;
        private double? earnedMarks;

        private StudentAnswer()
        {
        }

        public StudentAnswer(int examAttemptId, int questionId, string? selectedAnswer = null)
        {
            this.ExamAttemptId = examAttemptId;
            this.QuestionId = questionId;
            this.SelectedAnswer = selectedAnswer;
        }

        public int Revision {get;set;}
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

        public int ExamAttemptId
        {
            get { return examAttemptId; }
            private set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "ExamAttempt ID must be greater than 0.");
                examAttemptId = value;
            }
        }

        public int QuestionId
        {
            get { return questionId; }
            private set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Question ID must be greater than 0.");
                questionId = value;
            }
        }

        public string? SelectedAnswer
        {
            get { return selectedAnswer; }
            private set { selectedAnswer = string.IsNullOrWhiteSpace(value) ? null : value; }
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
            ArgumentNullException.ThrowIfNull(attempt);

            if (attempt.IsClosed)
                throw new InvalidOperationException("Cannot modify answer after submission or time expiration.");

            this.SelectedAnswer = newAnswer;
            this.IsCorrect = null;
            this.EarnedMarks = null;
        }

        public void AutoGrade(Question question)
        {
            ArgumentNullException.ThrowIfNull(question);

            if (string.IsNullOrWhiteSpace(this.SelectedAnswer))
            {
                this.IsCorrect = false;
                this.EarnedMarks = 0;
                return;
            }

            if (question.QuestionType == QuestionType.Coding && !question.ExactCodeMatch)
            {
                this.IsCorrect = null;
                this.EarnedMarks = null;
                return;
            }

            if (string.IsNullOrWhiteSpace(question.CorrectAnswer))
                throw new InvalidOperationException("Non-coding question must have a defined correct answer for auto-grading.");

            bool matched = this.SelectedAnswer.Trim()
                .Replace("\r\n","\n").Equals(question.CorrectAnswer.Trim().Replace("\r\n","\n"),
                    question.ExactCodeMatch ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);

            this.IsCorrect = matched;
            this.EarnedMarks = matched ? question.Marks : 0;
        }

        public void GradeCodingByAdmin(double marksAwarded, Question question)
        {
            ArgumentNullException.ThrowIfNull(question);

            if (question.QuestionType != QuestionType.Coding)
                throw new InvalidOperationException("Manual grading is only applicable to coding questions.");

            if (marksAwarded < 0 || marksAwarded > question.Marks)
                throw new ArgumentOutOfRangeException(nameof(marksAwarded), $"Marks must be between 0 and {question.Marks}.");

            this.EarnedMarks = marksAwarded;
            this.IsCorrect = marksAwarded == question.Marks;
        }
        //علاقة الاجابة بالتسليم
        [ForeignKey(nameof(ExamAttemptId))]
        public ExamAttempt? ExamAttempt { get; private set; }
        //علاقة الاجابة بالسؤال
        [ForeignKey(nameof(QuestionId))]
        public Question? Question { get; private set; }
    }
}