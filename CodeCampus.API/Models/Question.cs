using CodeCampus.API.Roles;
using System.ComponentModel.DataAnnotations.Schema;
namespace CodeCampus.API.Models
{
    public abstract class Question
    {
        private int id;
        private int examId;
        private string questionText = string.Empty;
        private QuestionType questionType;
        private double marks;
        private string? optionJson;
        private string? correctAnswer;

        protected Question()
        {
        }

        protected Question(
            int examId,
            string questionText,
            QuestionType questionType,
            double marks,
            string? optionJson = null,
            string? correctAnswer = null)
        {
            this.ExamId = examId;
            this.QuestionText = questionText;
            this.QuestionType = questionType;
            this.Marks = marks;
            this.OptionJson = optionJson;
            this.CorrectAnswer = correctAnswer;
        }

        public int Id
        {
            get { return id; }
            private set { id = value; }
        }

        public int ExamId
        {
            get { return examId; }
            private set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Exam ID must be greater than 0.");
                examId = value;
            }
        }

        public string QuestionText
        {
            get { return questionText; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Question text cannot be empty.");
                questionText = value.Trim();
            }
        }

        public QuestionType QuestionType
        {
            get { return questionType; }
            protected set { questionType = value; }
        }

        public double Marks
        {
            get { return marks; }
            set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Marks must be greater than 0.");
                marks = value;
            }
        }

        public string? OptionJson
        {
            get { return optionJson; }
            set
            {
                if (value != null && string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Option JSON cannot be whitespace if provided.");
                optionJson = value?.Trim();
            }
        }

        public bool ExactCodeMatch { get; set; }
        public string? CorrectAnswer
        {
            get { return correctAnswer; }
            set
            {
                if (value != null && string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Correct answer cannot be whitespace if provided.");
                correctAnswer = value?.Trim();
            }
        }
        //العلاقة بين السؤال والامتحان
        [ForeignKey(nameof(ExamId))]
        public Exam? Exam { get; private set; }
        //علاقة السؤال بالاجابة
        public ICollection<StudentAnswer> StudentAnswers { get; set; } = new List<StudentAnswer>();
    }
}