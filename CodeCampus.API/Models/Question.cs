using CodeCampus.API.Roles;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace CodeCampus.API.Models
{
    public abstract class Question
    {
        private int id;
        private string questionText = string.Empty;
        private QuestionType questionType;
        private double marks;
        private string? optionJson = null;
        private string correctAnswer = string.Empty;
        protected Question()
        {
            this.QuestionType = QuestionType.MultipleChoice;
        }
        protected Question(string questionText, QuestionType questionType, double marks, string? optionJson, string correctAnswer)
        {
            this.QuestionText = questionText;
            this.QuestionType = questionType;
            this.Marks = marks;
            this.OptionJson = optionJson;
            this.CorrectAnswer = correctAnswer;
        }
        public int Id
        {
            get { return id; }
           private set
            {
                if (value <= 0)
                    throw new ArgumentException("Question ID must be greater than 0.");
                id = value;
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
                if (value < 0)
                    throw new ArgumentException("Marks cannot be negative.");
                marks = value;
            }
        }
        public string? OptionJson
        {
            get { return optionJson; }
            set 
            { 
                if(value != null && string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Option JSON cannot be empty if provided.");
                optionJson = value?.Trim(); 
            }
        }
        public string CorrectAnswer
        {
            get { return correctAnswer; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Correct answer cannot be empty.");
                correctAnswer = value.Trim();
            }
        }
       
    }
}
