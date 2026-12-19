using CodeCampus.API.Roles;
using System.ComponentModel.DataAnnotations;

namespace CodeCampus.API.DTOs
{
    public record CreateQuestionDto
    {
        [Range(1, int.MaxValue)]
        public int ExamId { get; init; }

        [Required]
        public string QuestionText { get; init; } = string.Empty;

        [Required]
        public QuestionType QuestionType { get; init; }

        [Range(0.5, 100)]
        public double Marks { get; init; }

        public string? OptionJson { get; init; }
        public string? CorrectAnswer { get; init; }

        // لأسئلة البرمجة فقط (Coding)
        public string? ProgrammingLanguage { get; init; }
        public string? StarterCode { get; init; }
    }

    public record DisplayQuestionDto
    {
        public int Id { get; init; }
        public int ExamId { get; init; }
        public string QuestionText { get; init; } = string.Empty;
        public QuestionType QuestionType { get; init; }
        public double Marks { get; init; }
        public string? OptionJson { get; init; }
        public string? CorrectAnswer { get; init; }
        public string? ProgrammingLanguage { get; init; }
        public string? StarterCode { get; init; }
    }

    public record StudentQuestionDto
    {
        public int Id { get; init; }
        public int ExamId { get; init; }
        public string QuestionText { get; init; } = string.Empty;
        public QuestionType QuestionType { get; init; }
        public double Marks { get; init; }
        public string? OptionJson { get; init; }
        public string? ProgrammingLanguage { get; init; }
        public string? StarterCode { get; init; }
    }
}