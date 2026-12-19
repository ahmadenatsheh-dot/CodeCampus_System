using CodeCampus.API.DTOs;
using CodeCampus.API.Models;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services
{
    public class ExamAttemptService : IExamAttemptService
    {
        private readonly AppDbContext db;

        public ExamAttemptService(AppDbContext db)
        {
            this.db = db;
        }

        public async Task<DisplayExamAttemptDto> StartAttemptAsync(StartExamAttemptDto dto)
        {
            var exam = await db.Exams.FirstOrDefaultAsync(e => e.Id == dto.ExamId);
            if (exam == null)
                throw new KeyNotFoundException($"Exam with ID '{dto.ExamId}' was not found.");

            bool studentExists = await db.Students.AnyAsync(s => s.Id == dto.StudentId);
            if (!studentExists)
                throw new KeyNotFoundException($"Student with ID '{dto.StudentId}' was not found.");

            if (!exam.CanStartNewAttempt)
                throw new InvalidOperationException("Exam is not currently available for a new attempt.");

            int previousAttempts = await db.ExamAttempts.CountAsync(a =>
                a.ExamId == dto.ExamId && a.StudentId == dto.StudentId);

            if (previousAttempts >= exam.MaxAttempts)
                throw new InvalidOperationException($"Maximum number of attempts ({exam.MaxAttempts}) has been reached.");

            var attempt = new ExamAttempt(exam, dto.StudentId, previousAttempts + 1);
            db.ExamAttempts.Add(attempt);
            await db.SaveChangesAsync();

            return MapToDisplayDto(attempt);
        }

        public async Task<DisplayExamAttemptDto?> RecordViolationAsync(int attemptId)
        {
            var attempt = await db.ExamAttempts.FirstOrDefaultAsync(a => a.Id == attemptId);
            if (attempt == null)
                return null;

            attempt.RegisterViolation();
            await db.SaveChangesAsync();

            return MapToDisplayDto(attempt);
        }

        public async Task<DisplayExamAttemptDto?> SubmitAttemptAsync(int attemptId)
        {
            var attempt = await db.ExamAttempts.FirstOrDefaultAsync(a => a.Id == attemptId);
            if (attempt == null)
                return null;

            if (attempt.IsSubmitted)
                throw new InvalidOperationException("Attempt has already been submitted.");

            double totalScore = await db.StudentAnswers
                .Where(a => a.ExamAttemptId == attemptId)
                .SumAsync(a => a.EarnedMarks ?? 0);

            attempt.Submit(totalScore);
            await db.SaveChangesAsync();

            return MapToDisplayDto(attempt);
        }

        public async Task<DisplayExamAttemptDto?> GetAttemptByIdAsync(int attemptId)
        {
            var attempt = await db.ExamAttempts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == attemptId);

            return attempt == null ? null : MapToDisplayDto(attempt);
        }

        private static DisplayExamAttemptDto MapToDisplayDto(ExamAttempt a) => new()
        {
            Id = a.Id,
            ExamId = a.ExamId,
            StudentId = a.StudentId,
            AttemptNumber = a.AttemptNumber,
            StartedAt = a.StartedAt,
            ExpiresAt = a.ExpiresAt,
            SubmittedAt = a.SubmittedAt,
            TotalScore = a.TotalScore,
            IsSubmitted = a.IsSubmitted,
            ViolationCount = a.ViolationCount,
            MaxAllowedViolations = a.MaxAllowedViolations
        };
    }
}