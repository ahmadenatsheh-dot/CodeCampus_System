using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface ISemesterService
    {
        Task<DisplaySemesterDto> SynchronizeCurrentSemesterAsync();
        Task<DisplaySemesterDto?> GetSemesterByIdAsync(int semesterId);
        Task<DisplaySemesterDto?> GetActiveSemesterAsync();
        Task<IEnumerable<DisplaySemesterDto>> GetAllSemestersAsync(bool onlyActive = false);
    }
}
