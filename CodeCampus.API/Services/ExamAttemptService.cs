using CodeCampus.API.DTOs;
using CodeCampus.API.Models;
using CodeCampus.API.Roles;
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

        public async Task<StudentExamAttemptDto> StartAttemptAsync(int studentId, StartExamAttemptDto dto)
        {
            var exam = await db.Exams.FirstOrDefaultAsync(e => e.Id == dto.ExamId);
            if (exam == null)
                throw new KeyNotFoundException($"Exam with ID '{dto.ExamId}' was not found.");

            bool studentExists = await db.Students.AnyAsync(s => s.Id == studentId);
            if (!studentExists)
                throw new KeyNotFoundException("Student account was not found.");

            bool isEnrolled = await db.Enrollments.AnyAsync(e =>
                e.StudentId == studentId &&
                e.SectionId == exam.SectionId &&
                e.IsActive);

            if (!isEnrolled)
                throw new InvalidOperationException("You are not actively enrolled in this section.");

            if (!exam.CanStartNewAttempt)
                throw new InvalidOperationException("Exam is not currently available for a new attempt.");

            bool hasActiveAttempt = await db.ExamAttempts.AnyAsync(a =>
                a.ExamId == dto.ExamId &&
                a.StudentId == studentId &&
                !a.IsSubmitted &&
                a.ExpiresAt > DateTime.UtcNow);

            if (hasActiveAttempt)
                throw new InvalidOperationException("You already have an active attempt for this exam.");

            int previousAttempts = await db.ExamAttempts.CountAsync(a =>
                a.ExamId == dto.ExamId && a.StudentId == studentId);

            if (previousAttempts >= exam.MaxAttempts)
                throw new InvalidOperationException($"Maximum number of attempts ({exam.MaxAttempts}) has been reached.");

            var attempt = new ExamAttempt(exam, studentId, previousAttempts + 1);
            db.ExamAttempts.Add(attempt);
            await db.SaveChangesAsync();

            return MapToStudentDto(attempt);
        }

        public async Task<StudentExamAttemptDto?> RecordViolationAsync(int attemptId, int studentId, ViolationType type)
        {
            var attempt = await db.ExamAttempts.FirstOrDefaultAsync(a => a.Id == attemptId);
            if (attempt == null)
                return null;

            if (attempt.StudentId != studentId)
                throw new UnauthorizedAccessException("You are not authorized to modify this exam attempt.");

            bool wasSubmitted = attempt.IsSubmitted;
            attempt.RegisterViolation(type);

            if (!wasSubmitted && attempt.IsSubmitted)
            {
                var answers = await db.StudentAnswers
                    .Where(a => a.ExamAttemptId == attemptId)
                    .ToListAsync();

                attempt.RecalculateTotalScore(answers);
            }

            await db.SaveChangesAsync();

            return MapToStudentDto(attempt);
        }

        public async Task<StudentExamAttemptDto?> SubmitAttemptAsync(int attemptId, int studentId)
        {
            var attempt = await db.ExamAttempts.FirstOrDefaultAsync(a => a.Id == attemptId);
            if (attempt == null)
                return null;

            if (attempt.StudentId != studentId)
                throw new UnauthorizedAccessException("You are not authorized to submit this exam attempt.");

            if (attempt.IsSubmitted)
                throw new InvalidOperationException("Attempt has already been submitted.");

            double totalScore = await db.StudentAnswers
                .Where(a => a.ExamAttemptId == attemptId)
                .SumAsync(a => a.EarnedMarks ?? 0);

            attempt.Submit(totalScore);
            await db.SaveChangesAsync();

            return MapToStudentDto(attempt);
        }

        public async Task<StudentExamAttemptDto?> GetAttemptByIdAsync(int attemptId, int actorUserId, string actorRole)
        {
            var attempt = await db.ExamAttempts
                .AsNoTracking()
                .Include(a => a.Exam)
                    .ThenInclude(e => e!.Section)
                .FirstOrDefaultAsync(a => a.Id == attemptId);

            if (attempt == null)
                return null;

            if (actorRole == "Student" && attempt.StudentId != actorUserId)
                throw new UnauthorizedAccessException("You are not authorized to view this exam attempt.");

            if (actorRole == "Instructor" && attempt.Exam?.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You are not authorized to view attempts for this section.");

            return actorRole is "Admin" or "Instructor"
                ? MapToDisplayDto(attempt)
                : MapToStudentDto(attempt);
        }

        public async Task<IEnumerable<StudentExamAttemptDto>> GetMyAttemptsAsync(int studentId)
        {
            var attempts = await db.ExamAttempts
                .AsNoTracking()
                .Where(a => a.StudentId == studentId)
                .OrderByDescending(a => a.StartedAt)
                .ToListAsync();

            return attempts.Select(MapToStudentDto);
        }

        private static StudentExamAttemptDto MapToStudentDto(ExamAttempt a) => new()
        {
            Id = a.Id,
            ExamId = a.ExamId,
            StudentId = a.StudentId,
            AttemptNumber = a.AttemptNumber,
            StartedAt = a.StartedAt,
            ExpiresAt = a.ExpiresAt,
            SubmittedAt = a.SubmittedAt,
            TotalScore = a.TotalScore,
            IsSubmitted = a.IsSubmitted
        };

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
            ScreenshotViolations = a.ScreenshotViolations,
            CopyPasteViolations = a.CopyPasteViolations,
            TabExitViolations = a.TabExitViolations,
            MaxAllowedViolations = a.MaxAllowedViolations
        };
    }
}