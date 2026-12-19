using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface IEnrollmentService
    {
        Task<DisplayEnrollmentDto> CreateEnrollmentAsync(CreateEnrollmentDto createEnrollmentDto);
        Task<DisplayEnrollmentDto?> UpdateEnrollmentAsync(int enrollmentId, UpdateEnrollmentDto updateEnrollmentDto);
        Task<bool> DeleteEnrollmentAsync(int enrollmentId);
        Task<DisplayEnrollmentDto> EnrollByJoinCodeAsync(EnrollByJoinCodeDto enrollDto);
        Task<DisplayEnrollmentDto?> GetEnrollmentByIdAsync(int enrollmentId);
        Task<IEnumerable<DisplayEnrollmentDto>> GetEnrollmentsByStudentIdAsync(int studentId);
        Task<IEnumerable<DisplayEnrollmentDto>> GetEnrollmentsBySectionIdAsync(int sectionId);
    }
}