using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface IExamService
    {
        Task<DisplayExamDto> CreateExamAsync(CreateExamDto examDto);
        Task<DisplayExamDto?> UpdateExamAsync(int examId, UpdateExamDto examDto);
        Task<DisplayExamDto?> GetExamByIdAsync(int examId);
        Task<IEnumerable<DisplayExamDto>> GetExamsBySectionIdAsync(int sectionId, bool onlyVisible = false);
        Task<IEnumerable<DisplayExamDto>> GetAllExamsAsync(bool onlyVisible = false);
        Task<DisplayExamDto?> GetExamByTitleAsync(int sectionId, string title);
        Task<bool> PublishExamAsync(int examId);
        Task<bool> CloseExamAsync(int examId);
        Task<bool> DeleteExamAsync(int examId);
    }
}