using System.ComponentModel.DataAnnotations;

namespace CodeCampus.API.DTOs
{
    public record SubmitAnswerDto
    {
        [Range(1, int.MaxValue)]
        public int ExamAttemptId { get; init; }

        [Range(1, int.MaxValue)]
        public int QuestionId { get; init; }

        public string? SelectedAnswer { get; init; }
    }

    public record GradeAnswerDto
    {
        [Range(0, 100)]
        public double MarksAwarded { get; init; }
    }

    public record DisplayStudentAnswerDto
    {
        public int Id { get; init; }
        public int ExamAttemptId { get; init; }
        public int QuestionId { get; init; }
        public string? SelectedAnswer { get; init; }
        public bool? IsCorrect { get; init; }
        public double? EarnedMarks { get; init; }
    }
}