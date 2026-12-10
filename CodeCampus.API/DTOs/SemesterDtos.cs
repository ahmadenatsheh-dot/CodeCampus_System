using CodeCampus.API.Roles;

namespace CodeCampus.API.DTOs
{
    public record DisplaySemesterDto
    {
        public int Id { get; init; }
        public SemesterType Type { get; init; }
        public string DisplayName { get; init; } = string.Empty;
        public DateTime StartDate { get; init; }
        public DateTime EndDate { get; init; }
        public bool IsActive { get; init; }
        public bool IsCurrentlyOpen { get; init; }
    }
}