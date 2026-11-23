using CodeCampus.API.Models;
using CodeCampus.API.Roles;

namespace CodeCampus.API.QuestionModels
{
    public class True_FalseQuestion : Question
    {
        private True_FalseQuestion()
        {
        }

        public True_FalseQuestion(int examId, string questionText, double marks, string correctAnswer)
            : base(examId, questionText, QuestionType.TrueFalse, marks, null, correctAnswer)
        {
        }
    }
}