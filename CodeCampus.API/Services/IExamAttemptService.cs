using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface IExamAttemptService
    {
        Task<DisplayExamAttemptDto> StartAttemptAsync(StartExamAttemptDto dto);
        Task<DisplayExamAttemptDto?> RecordViolationAsync(int attemptId);
        Task<DisplayExamAttemptDto?> SubmitAttemptAsync(int attemptId);
        Task<DisplayExamAttemptDto?> GetAttemptByIdAsync(int attemptId);
    }
}