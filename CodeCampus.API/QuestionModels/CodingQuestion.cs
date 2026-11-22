using CodeCampus.API.Models;
using CodeCampus.API.Roles;

namespace CodeCampus.API.QuestionModels
{
    public class CodingQuestion : Question
    {
        private string programmingLanguage = string.Empty;
        private string? starterCode;

        public CodingQuestion() : base()
        {
            this.QuestionType = QuestionType.Coding;
        }

        public CodingQuestion(
            string questionText,
            double marks,
            string programmingLanguage,
            string correctAnswer,
            string? starterCode = null)
            : base(questionText, QuestionType.Coding, marks, null, correctAnswer)
        {
            this.ProgrammingLanguage = programmingLanguage;
            this.StarterCode = starterCode;
        }

        public string ProgrammingLanguage
        {
            get { return programmingLanguage; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Programming language cannot be empty.");
                programmingLanguage = value.Trim();
            }
        }

        public string? StarterCode
        {
            get { return starterCode; }
            set { starterCode = string.IsNullOrWhiteSpace(value) ? null : value; }
        }
    }
}