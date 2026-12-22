using System.ComponentModel.DataAnnotations;

namespace CodeCampus.API.DTOs
{
    public record CreateCourseDto
    {
        [StringLength(254)] public string? InstructorKey { get; init; }
        [Required(ErrorMessage = "Course name is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Course name must be between 3 and 100 characters.")]
        public string CourseName { get; init; } = string.Empty;

        [Required(ErrorMessage = "Course code is required.")]
        [RegularExpression(@"^\d+$", ErrorMessage = "Course code must contain numbers only.")]
        [StringLength(20, MinimumLength = 2, ErrorMessage = "Course code must be between 2 and 20 digits.")]
        public string CourseCode { get; init; } = string.Empty;

        [StringLength(500, ErrorMessage = "Course description cannot exceed 500 characters.")]
        public string? CourseDescription { get; init; } = null;
    }

    public record UpdateCourseDto
    {
        [Required(ErrorMessage = "Course name is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Course name must be between 3 and 100 characters.")]
        public string CourseName { get; init; } = string.Empty;

        [Required(ErrorMessage = "Course code is required.")]
        [RegularExpression(@"^\d+$", ErrorMessage = "Course code must contain numbers only.")]
        [StringLength(20, MinimumLength = 2, ErrorMessage = "Course code must be between 2 and 20 digits.")]
        public string CourseCode { get; init; } = string.Empty;

        [StringLength(500, ErrorMessage = "Course description cannot exceed 500 characters.")]
        public string? CourseDescription { get; init; } = null;
    }

    public record DisplayCourseDto
    {
        public int Id { get; init; } = 0;
        public string CourseName { get; init; } = string.Empty;
        public string CourseCode { get; init; } = string.Empty;
        public string? CourseDescription { get; init; } = null;
        public bool IsActive { get; init; } = false;
        public DateTime CreatedAt { get; init; } = DateTime.MinValue;
    }
}