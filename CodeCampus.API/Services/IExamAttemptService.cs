using CodeCampus.API.DTOs;
using CodeCampus.API.Roles;

namespace CodeCampus.API.Services
{
    public interface IExamAttemptService
    {
        Task<StudentExamAttemptDto> StartAttemptAsync(int studentId, StartExamAttemptDto dto);
        Task<StudentExamAttemptDto?> RecordViolationAsync(int attemptId, int studentId, ViolationType type, Guid? eventKey = null);
        Task<StudentExamAttemptDto?> SubmitAttemptAsync(int attemptId, int studentId);
        Task<StudentExamAttemptDto?> GetAttemptByIdAsync(int attemptId, int actorUserId, string actorRole);
        Task<IEnumerable<StudentExamAttemptDto>> GetMyAttemptsAsync(int studentId);
    }
}