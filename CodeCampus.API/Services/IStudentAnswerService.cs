using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface IStudentAnswerService
    {
        Task<DisplayStudentAnswerDto> SaveOrUpdateAnswerAsync(int studentId, SubmitAnswerDto dto);
        Task<DisplayStudentAnswerDto?> ManualGradeAsync(int answerId, GradeAnswerDto dto, int actorUserId, bool isAdmin);
        Task<IEnumerable<DisplayStudentAnswerDto>> GetAnswersByAttemptIdAsync(int attemptId, int actorUserId, string actorRole);
    }
}