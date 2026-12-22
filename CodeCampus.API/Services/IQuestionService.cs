using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface IQuestionService
    {
        Task<List<DisplayQuestionDto>> CreateBatchAsync(List<CreateQuestionDto> items,int actorUserId,bool isAdmin);
        Task<DisplayQuestionDto> CreateQuestionAsync(CreateQuestionDto dto, int actorUserId, bool isAdmin);
        Task<IEnumerable<DisplayQuestionDto>> GetQuestionsByExamIdAsync(int examId, int actorUserId, bool isAdmin);
        Task<IEnumerable<StudentQuestionDto>> GetStudentQuestionsByExamIdAsync(int examId, int actorUserId, string actorRole);
        Task<bool> DeleteQuestionAsync(int questionId, int actorUserId, bool isAdmin);
    }
}