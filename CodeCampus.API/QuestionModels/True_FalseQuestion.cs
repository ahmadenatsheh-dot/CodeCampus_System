
using CodeCampus.API.Models;
using CodeCampus.API.Roles;
namespace CodeCampus.API.QuestionModels
{
    public class True_FalseQuestion : Question
    {
        public True_FalseQuestion(string questionText, double marks, string correctAnswer)
            : base(questionText, QuestionType.TrueFalse, marks, null, correctAnswer)
        {
        }
        public True_FalseQuestion(): base()
            
        {
            this.QuestionType = QuestionType.TrueFalse;
        }
    }
}
