using CodeCampus.API.DTOs;
using CodeCampus.API.Models;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services
{
    public class StudentAnswerService : IStudentAnswerService
    {
        private readonly AppDbContext db;

        public StudentAnswerService(AppDbContext db)
        {
            this.db = db;
        }

        public async Task<DisplayStudentAnswerDto> SaveOrUpdateAnswerAsync(SubmitAnswerDto dto)
        {
            var attempt = await db.ExamAttempts.FirstOrDefaultAsync(a => a.Id == dto.ExamAttemptId);
            if (attempt == null)
                throw new KeyNotFoundException($"ExamAttempt with ID '{dto.ExamAttemptId}' was not found.");

            var question = await db.Questions.FirstOrDefaultAsync(q => q.Id == dto.QuestionId);
            if (question == null)
                throw new KeyNotFoundException($"Question with ID '{dto.QuestionId}' was not found.");

            var existing = await db.StudentAnswers.FirstOrDefaultAsync(a =>
                a.ExamAttemptId == dto.ExamAttemptId && a.QuestionId == dto.QuestionId);

            if (existing == null)
            {
                if (attempt.IsClosed)
                    throw new InvalidOperationException("Cannot submit answer after submission or time expiration.");

                existing = new StudentAnswer(dto.ExamAttemptId, dto.QuestionId, dto.SelectedAnswer);
                existing.AutoGrade(question);
                db.StudentAnswers.Add(existing);
            }
            else
            {
                existing.UpdateAnswer(dto.SelectedAnswer, attempt);
                existing.AutoGrade(question);
            }

            await db.SaveChangesAsync();
            return MapToDisplayDto(existing);
        }

        public async Task<DisplayStudentAnswerDto?> ManualGradeAsync(int answerId, GradeAnswerDto dto)
        {
            var answer = await db.StudentAnswers
                .Include(a => a.Question)
                .FirstOrDefaultAsync(a => a.Id == answerId);

            if (answer == null)
                return null;

            if (answer.Question == null)
                throw new KeyNotFoundException($"Question associated with answer ID '{answerId}' was not found.");

            answer.GradeCodingByAdmin(dto.MarksAwarded, answer.Question);
            await db.SaveChangesAsync();

            return MapToDisplayDto(answer);
        }

        public async Task<IEnumerable<DisplayStudentAnswerDto>> GetAnswersByAttemptIdAsync(int attemptId)
        {
            var answers = await db.StudentAnswers
                .AsNoTracking()
                .Where(a => a.ExamAttemptId == attemptId)
                .ToListAsync();

            return answers.Select(MapToDisplayDto);
        }

        private static DisplayStudentAnswerDto MapToDisplayDto(StudentAnswer a) => new()
        {
            Id = a.Id,
            ExamAttemptId = a.ExamAttemptId,
            QuestionId = a.QuestionId,
            SelectedAnswer = a.SelectedAnswer,
            IsCorrect = a.IsCorrect,
            EarnedMarks = a.EarnedMarks
        };
    }
}