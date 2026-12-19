using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface IStudentAnswerService
    {
        Task<DisplayStudentAnswerDto> SaveOrUpdateAnswerAsync(SubmitAnswerDto dto);
        Task<DisplayStudentAnswerDto?> ManualGradeAsync(int answerId, GradeAnswerDto dto);
        Task<IEnumerable<DisplayStudentAnswerDto>> GetAnswersByAttemptIdAsync(int attemptId);
    }
}