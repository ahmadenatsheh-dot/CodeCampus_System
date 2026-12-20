using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface IExamService
    {
        Task<DisplayExamDto> CreateExamAsync(CreateExamDto examDto, int actorUserId, bool isAdmin);
        Task<DisplayExamDto?> UpdateExamAsync(int examId, UpdateExamDto examDto, int actorUserId, bool isAdmin);
        Task<StudentExamDto?> GetExamByTitleAsync(int sectionId, string title, int actorUserId, string actorRole);
        Task<IEnumerable<StudentExamDto>> GetAllExamsAsync(bool onlyVisible, int actorUserId, string actorRole);
        Task<StudentExamDto?> GetExamByIdAsync(int examId, int actorUserId, string actorRole);
        Task<IEnumerable<StudentExamDto>> GetExamsBySectionIdAsync(int sectionId, bool onlyVisible, int actorUserId, string actorRole);
        Task<bool> PublishExamAsync(int examId, int actorUserId, bool isAdmin);
        Task<bool> CloseExamAsync(int examId, int actorUserId, bool isAdmin);
        Task<bool> DeleteExamAsync(int examId, int actorUserId, bool isAdmin);
    }
}