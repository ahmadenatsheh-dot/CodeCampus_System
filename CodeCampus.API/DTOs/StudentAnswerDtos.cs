using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;

namespace CodeCampus.API.DTOs
{
    public record SubmitAnswerDto
    {
        [Range(1, int.MaxValue)]
        public int ExamAttemptId { get; init; }

        [Range(1, int.MaxValue)]
        public int QuestionId { get; init; }

        public int Revision {get;init;}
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
        public int Revision {get;init;}
        public string? SelectedAnswer { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? IsCorrect { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? EarnedMarks { get; init; }
    }
}