using System.ComponentModel.DataAnnotations;

namespace CodeCampus.API.DTOs
{
   public record CreateEnrollmentDto
    {
        //int studentId, int sectionId, DateTime? enrolledAt = null
        [Range(1, int.MaxValue, ErrorMessage = "StudentId must be greater than 0.")]
        public int StudentId { get; init; }
        [Range(1, int.MaxValue, ErrorMessage = "SectionId must be greater than 0.")]
        public int SectionId { get; init; }
    }
    public record EnrollByJoinCodeDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "StudentId must be greater than 0.")]
        public int StudentId { get; init; }

        [Required(ErrorMessage = "Join code is required.")]
        [StringLength(20, MinimumLength = 4, ErrorMessage = "Join code must be between 4 and 20 characters.")]
        public string JoinCode { get; init; } = string.Empty;
    }
    public record UpdateEnrollmentDto
    {
        
        [Range(1, int.MaxValue, ErrorMessage = "SectionId must be greater than 0.")]
        public int SectionId { get; init; }
    }
    public record DisplayEnrollmentDto
    {
        public int Id { get; init; }
        public int StudentId { get; init; }
        public int SectionId { get; init; }
        public DateTime EnrolledAt { get; init; }
    }
}
