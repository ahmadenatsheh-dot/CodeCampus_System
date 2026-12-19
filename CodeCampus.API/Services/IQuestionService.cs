using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface IQuestionService
    {
        Task<DisplayQuestionDto> CreateQuestionAsync(CreateQuestionDto dto);
        Task<IEnumerable<DisplayQuestionDto>> GetQuestionsByExamIdAsync(int examId);
        Task<IEnumerable<StudentQuestionDto>> GetStudentQuestionsByExamIdAsync(int examId);
        Task<bool> DeleteQuestionAsync(int questionId);
    }
}