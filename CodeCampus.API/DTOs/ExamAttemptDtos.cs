using System.ComponentModel.DataAnnotations;

namespace CodeCampus.API.DTOs
{
    public record StartExamAttemptDto
    {
        [Range(1, int.MaxValue)]
        public int ExamId { get; init; }

        [Range(1, int.MaxValue)]
        public int StudentId { get; init; }
    }

    public record DisplayExamAttemptDto
    {
        public int Id { get; init; }
        public int ExamId { get; init; }
        public int StudentId { get; init; }
        public int AttemptNumber { get; init; }
        public DateTime StartedAt { get; init; }
        public DateTime ExpiresAt { get; init; }
        public DateTime? SubmittedAt { get; init; }
        public double? TotalScore { get; init; }
        public bool IsSubmitted { get; init; }
        public int ViolationCount { get; init; }
        public int? MaxAllowedViolations { get; init; }
    }
}