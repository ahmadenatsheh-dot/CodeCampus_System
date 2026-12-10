using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface ISemesterService
    {
        Task<DisplaySemesterDto> CreateCurrentSemesterAsync();
        Task<DisplaySemesterDto?> GetSemesterByIdAsync(int semesterId);
        Task<DisplaySemesterDto?> GetActiveSemesterAsync();
        Task<IEnumerable<DisplaySemesterDto>> GetAllSemestersAsync(bool onlyActive = false);
        Task<bool> ActivateSemesterAsync(int semesterId);
        Task<bool> DeactivateSemesterAsync(int semesterId);
    }
}