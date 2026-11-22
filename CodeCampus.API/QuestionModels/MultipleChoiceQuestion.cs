using CodeCampus.API.Models;
using CodeCampus.API.Roles;
namespace CodeCampus.API.QuestionModels
{
    public class MultipleChoiceQuestion : Question
    {
        public MultipleChoiceQuestion(string questionText, double marks, string optionJson, string correctAnswer)
            : base(questionText, QuestionType.MultipleChoice, marks, optionJson, correctAnswer)
        {
            if(string.IsNullOrWhiteSpace(optionJson))
                throw new ArgumentException("Option JSON cannot be empty for multiple-choice questions.");
        }
        public MultipleChoiceQuestion() : base()
        {
            this.QuestionType = QuestionType.MultipleChoice;
        }
    }
}
