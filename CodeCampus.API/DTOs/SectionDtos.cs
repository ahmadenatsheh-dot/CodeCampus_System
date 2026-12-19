using System.ComponentModel.DataAnnotations;

namespace CodeCampus.API.DTOs
{
    public record CreateSectionDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "CourseId must be greater than 0.")]
        public int CourseId { get; init; }
        [Range(1, int.MaxValue, ErrorMessage = "SemesterId must be greater than 0.")]
        public int SemesterId { get; init; }
        [Range(1, int.MaxValue, ErrorMessage = "InstructorId must be greater than 0.")]
        public int InstructorId { get; init; }
        [Range(1, int.MaxValue, ErrorMessage = "Section number must be greater than 0.")]
        public int SectionNumber { get; init; }
        [Range(1, int.MaxValue, ErrorMessage = "Max capacity must be greater than 0.")]
        public int? MaxCapacity { get; init; }

        //int courseId, int semesterId, int instructorId, int sectionNumber, int? maxCapacity = null
    }
    public record UpdateSectionDto
    {
       
        [Range(1, int.MaxValue, ErrorMessage = "Section number must be greater than 0.")]
        public int SectionNumber { get; init; }
        [Range(1, int.MaxValue, ErrorMessage = "Max capacity must be greater than 0.")]
        public int? MaxCapacity { get; init; }
    }
    public record DisplaySectionDto
    {
        public int Id { get; init; }
        public int CourseId { get; init; }
        public int SemesterId { get; init; }
        public int InstructorId { get; init; }
        public int SectionNumber { get; init; }
        public int? MaxCapacity { get; init; }
        public string JoinCode { get; init; } = string.Empty;
        public bool IsActive { get; init; }
        public DateTime CreatedAt { get; init; }

        /*private int id;
        private int courseId;
        private int semesterId;
        private int instructorId;
        private int sectionNumber;
        private int? maxCapacity;
        private string joinCode = string.Empty;
        private bool isActive;
        private DateTime createdAt;*/
    }
}
