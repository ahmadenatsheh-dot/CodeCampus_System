using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface ICourseService
    {
        Task<DisplayCourseDto> CreateCourseAsync(CreateCourseDto dto);
        Task<DisplayCourseDto> UpdateCourseAsync(string courseCode, UpdateCourseDto dto);
        Task<DisplayCourseDto?> GetCourseByCodeAsync(string courseCode);
        Task<IEnumerable<DisplayCourseDto>> GetAllCoursesAsync(bool onlyActive = false);
        Task<bool> ActivateCourseAsync(string courseCode);
        Task<bool> DeactivateCourseAsync(string courseCode);
        Task<bool> DeleteCourseAsync(string courseCode);

    }
}
