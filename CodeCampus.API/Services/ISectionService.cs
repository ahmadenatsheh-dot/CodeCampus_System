using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface ISectionService
    {
         Task<DisplaySectionDto> CreateSectionAsync(CreateSectionDto createSectionDto);
         Task<DisplaySectionDto?> UpdateSectionAsync(int sectionId, UpdateSectionDto updateSectionDto);
         Task<bool> DeleteSectionAsync(int sectionId);
         Task<DisplaySectionDto?> GetSectionByIdAsync(int sectionId);
        Task<IEnumerable<DisplaySectionDto>> GetSectionsBySemesterIdAsync(int semesterId, bool onlyActive = false);
        Task<IEnumerable<DisplaySectionDto>> GetSectionsByInstructorIdAsync(int instructorId, bool onlyActive = false);
        Task<DisplaySectionDto?> GetSectionByJoinCodeAsync(string joinCode);
        Task<IEnumerable<DisplaySectionDto>> GetSectionsByCourseIdAsync(int courseId, bool onlyActive =false);
        Task<bool> ActivateSectionAsync(int sectionId);
        Task<bool> DeactivateSectionAsync(int sectionId);

    }
}
