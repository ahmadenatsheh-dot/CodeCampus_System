using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface IExamService
    {
        Task<DisplayExamDto> CreateExamAsync(CreateExamDto examDto, int actorUserId, bool isAdmin);
        Task<DisplayExamDto?> UpdateExamAsync(int examId, UpdateExamDto examDto, int actorUserId, bool isAdmin);
        Task<DisplayExamDto?> GetExamByTitleAsync(int sectionId, string title, int actorUserId, string actorRole);
        Task<IEnumerable<DisplayExamDto>> GetAllExamsAsync(bool onlyVisible, int actorUserId, string actorRole);
        Task<DisplayExamDto?> GetExamByIdAsync(int examId, int actorUserId, string actorRole);
        Task<IEnumerable<DisplayExamDto>> GetExamsBySectionIdAsync(int sectionId, bool onlyVisible, int actorUserId, string actorRole);
        Task<bool> PublishExamAsync(int examId, int actorUserId, bool isAdmin);
        Task<bool> CloseExamAsync(int examId, int actorUserId, bool isAdmin);
        Task<bool> DeleteExamAsync(int examId, int actorUserId, bool isAdmin);
    }
}