using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface ICourseService
    {
        Task<DisplayCourseDto> CreateCourseAsync(CreateCourseDto dto, int? actor = null, bool admin = false);
        Task<DisplayCourseDto> UpdateCourseAsync(int courseId, UpdateCourseDto dto);
        Task<DisplayCourseDto?> GetCourseByIdAsync(int courseId);
        Task<IEnumerable<DisplayCourseDto>> GetAllCoursesAsync(bool onlyActive = false);
        Task<bool> ActivateCourseAsync(int courseId);
        Task<bool> DeactivateCourseAsync(int courseId);
        Task<bool> DeleteCourseAsync(int courseId);

    }
}
