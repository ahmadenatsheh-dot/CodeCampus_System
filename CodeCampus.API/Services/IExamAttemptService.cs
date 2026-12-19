using CodeCampus.API.DTOs;
using CodeCampus.API.Roles;

namespace CodeCampus.API.Services
{
    public interface IExamAttemptService
    {
        Task<DisplayExamAttemptDto> StartAttemptAsync(int studentId, StartExamAttemptDto dto);
        Task<DisplayExamAttemptDto?> RecordViolationAsync(int attemptId, int studentId, ViolationType type);
        Task<DisplayExamAttemptDto?> SubmitAttemptAsync(int attemptId, int studentId);
        Task<DisplayExamAttemptDto?> GetAttemptByIdAsync(int attemptId, int actorUserId, string actorRole);
        Task<IEnumerable<DisplayExamAttemptDto>> GetMyAttemptsAsync(int studentId);
    }
}