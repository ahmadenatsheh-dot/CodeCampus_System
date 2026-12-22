using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CodeCampus.API.DTOs
{
    public record CreateSectionDto
    {
        [StringLength(100)] public string? DisplayName { get; init; }
        [Range(1, int.MaxValue, ErrorMessage = "CourseId must be greater than 0.")]
        public int CourseId { get; init; }

        [StringLength(254)] public string? InstructorKey { get; init; }
        // اختياري: للأدمن فقط عند تعيين مدرّس. إذا كان المستخدم مدرّساً يُقرأ من الـ JWT Token تلقائياً
        [Range(1, int.MaxValue, ErrorMessage = "InstructorId must be greater than 0.")]
        public int? InstructorId { get; init; }

        [Range(1, int.MaxValue, ErrorMessage = "Section number must be greater than 0.")]
        public int SectionNumber { get; init; }

        [Range(1, int.MaxValue, ErrorMessage = "Max capacity must be greater than 0.")]
        public int? MaxCapacity { get; init; }
    }

    public record UpdateSectionDto
    {
        [StringLength(100)] public string? DisplayName { get; init; }
        [Range(1, int.MaxValue, ErrorMessage = "Section number must be greater than 0.")]
        public int SectionNumber { get; init; }

        [Range(1, int.MaxValue, ErrorMessage = "Max capacity must be greater than 0.")]
        public int? MaxCapacity { get; init; }
    }

    public record DisplaySectionDto
    {
        [StringLength(100)] public string? DisplayName { get; init; }
        public int Id { get; init; }
        public int CourseId { get; init; }
        public int SemesterId { get; init; }
        public int SectionNumber { get; init; }
        public int? MaxCapacity { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? JoinCode { get; init; }
        public bool IsActive { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}