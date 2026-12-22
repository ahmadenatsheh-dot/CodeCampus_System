﻿using CodeCampus.API.Enums;
using System.ComponentModel.DataAnnotations;

namespace CodeCampus.API.DTOs
{
    public record CreateExamDto
    {
        public int[]? AdditionalSections {get;init;}
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "SectionId must be greater than 0.")]
        public int SectionId { get; init; }

        [Required]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "Title must be between 3 and 150 characters.")]
        public string Title { get; init; } = string.Empty;

        [Required]
        [Range(1, 600, ErrorMessage = "Duration must be between 1 and 600 minutes.")]
        public int DurationInMinutes { get; init; }

        [Required]
        public DateTime StartTime { get; init; }

        public DateTime? EndTime { get; init; }

        [Range(1, 100, ErrorMessage = "Max attempts must be at least 1.")]
        public int MaxAttempts { get; init; } = 1;
        public DateTime? PublishAt { get; init; }
        public bool HoldGrades { get; init; }

        [Range(0, 100, ErrorMessage = "Max allowed violations cannot be negative.")]
        public int? MaxAllowedViolations { get; init; }
    }

    public record UpdateExamDto
    {
        [Required]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "Title must be between 3 and 150 characters.")]
        public string Title { get; init; } = string.Empty;

        [Required]
        [Range(1, 600, ErrorMessage = "Duration must be between 1 and 600 minutes.")]
        public int DurationInMinutes { get; init; }

        [Required]
        public DateTime StartTime { get; init; }

        public DateTime? EndTime { get; init; }

        [Range(1, 100, ErrorMessage = "Max attempts must be at least 1.")]
        public int MaxAttempts { get; init; } = 1;
        public DateTime? PublishAt { get; init; }
        public bool HoldGrades { get; init; }

        [Range(0, 100, ErrorMessage = "Max allowed violations cannot be negative.")]
        public int? MaxAllowedViolations { get; init; }
    }

    public record StudentExamDto
    {
        public int[]? SectionIds {get;init;}
        public int Id { get; init; }
        public int SectionId { get; init; }
        public string Title { get; init; } = string.Empty;
        public int DurationInMinutes { get; init; }
        public DateTime StartTime { get; init; }
        public DateTime? EndTime { get; init; }
        public int MaxAttempts { get; init; }
        public bool IsUpcoming { get; init; }
        public bool IsExpired { get; init; }
        public bool CanStartNewAttempt { get; init; }
    }

    public record DisplayExamDto : StudentExamDto
    {
        public DateTime? PublishAt { get; init; }
        public bool HoldGrades { get; init; }
        public ExamStatus Status { get; init; }
        public int? MaxAllowedViolations { get; init; }
    }
}