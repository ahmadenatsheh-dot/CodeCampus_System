using CodeCampus.API.DTOs;
using CodeCampus.API.Enums;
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

        public async Task<DisplayStudentAnswerDto> SaveOrUpdateAnswerAsync(int studentId, SubmitAnswerDto dto)
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            await AttemptLock.AcquireAsync(db, dto.ExamAttemptId);
            var attempt = await db.ExamAttempts
                .Include(a => a.Exam)
                .FirstOrDefaultAsync(a => a.Id == dto.ExamAttemptId);

            if (attempt == null)
                throw new KeyNotFoundException($"ExamAttempt with ID '{dto.ExamAttemptId}' was not found.");

            if (attempt.StudentId != studentId)
                throw new UnauthorizedAccessException("You can only submit answers for your own exam attempt.");

            if (attempt.Exam == null || attempt.Exam.Status != ExamStatus.Published)
                throw new InvalidOperationException("Cannot submit or modify answers because this exam is no longer open.");

            if (!await db.Enrollments.AnyAsync(e => e.StudentId == studentId && e.IsActive &&
                e.SectionId == (attempt.OriginSection??attempt.Exam.SectionId) && e.Section != null && e.Section.IsActive &&
                e.Section.Semester != null))
                throw new UnauthorizedAccessException("Active enrollment in the current semester is required.");

            var question = await db.Questions.FirstOrDefaultAsync(q => q.Id == dto.QuestionId);
            if (question == null)
                throw new KeyNotFoundException($"Question with ID '{dto.QuestionId}' was not found.");

            if (question.ExamId != attempt.ExamId)
                throw new InvalidOperationException("This question does not belong to the exam of this attempt.");

            var existing = await db.StudentAnswers.FirstOrDefaultAsync(a =>
                a.ExamAttemptId == dto.ExamAttemptId && a.QuestionId == dto.QuestionId);

            if(attempt.IsClosed)throw new InvalidOperationException("Cannot edit after submission or time expiration.");
            if (dto.Revision!=(existing?.Revision??0)){
                if(existing!=null && existing.SelectedAnswer==dto.SelectedAnswer)return MapPending(existing);
                throw new InvalidOperationException("Stale answer revision.");
            }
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

            existing.Revision++;
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE AttemptContext SET LastSeen=UTC_TIMESTAMP(6) WHERE AttemptId={attempt.Id}");
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return MapPending(existing);
        }

        public async Task<DisplayStudentAnswerDto?> ManualGradeAsync(int answerId, GradeAnswerDto dto, int actorUserId, bool isAdmin)
        {
            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
            var attemptId = await db.StudentAnswers.Where(a => a.Id == answerId)
                .Select(a => (int?)a.ExamAttemptId).SingleOrDefaultAsync();
            if (attemptId == null) return null;
            await AttemptLock.AcquireAsync(db, attemptId.Value);
            var answer = await db.StudentAnswers
                .Include(a => a.Question)
                .Include(a => a.ExamAttempt)
                    .ThenInclude(ea => ea!.Exam)
                        .ThenInclude(e => e!.Section)
                .FirstOrDefaultAsync(a => a.Id == answerId);

            if (answer == null)
                return null;

            if (!isAdmin && answer.ExamAttempt?.Exam?.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only grade answers for exams in your own sections.");

            if (answer.Question == null)
                throw new KeyNotFoundException($"Question associated with answer ID '{answerId}' was not found.");

            if (answer.ExamAttempt?.IsSubmitted != true)
                throw new InvalidOperationException("Wait for submission before grading.");
            var prior=answer.ExamAttempt.TotalScore;var earned=answer.EarnedMarks;
            answer.GradeCodingByAdmin(dto.MarksAwarded, answer.Question);

            if (answer.ExamAttempt != null && answer.ExamAttempt.IsClosed)
            {
                var attemptAnswers = await db.StudentAnswers
                    .Where(a => a.ExamAttemptId == answer.ExamAttemptId)
                    .ToListAsync();

                answer.ExamAttempt.RecalculateTotalScore(attemptAnswers);
                await db.Write("answer",answer.Id,"manual",actorUserId,earned,answer.EarnedMarks);
                await db.Write("attempt",answer.ExamAttemptId,"manual question",actorUserId,prior,answer.ExamAttempt.TotalScore);
            }

            await db.SaveChangesAsync();

            await tx.CommitAsync();
            return MapToDisplayDto(answer);
        }

        public async Task<IEnumerable<DisplayStudentAnswerDto>> GetAnswersByAttemptIdAsync(int attemptId, int actorUserId, string actorRole)
        {
            var attempt = await db.ExamAttempts
                .AsNoTracking()
                .Include(a => a.Exam)
                    .ThenInclude(e => e!.Section)
                .FirstOrDefaultAsync(a => a.Id == attemptId);

            if (attempt == null)
                throw new KeyNotFoundException($"Attempt with ID '{attemptId}' was not found.");

            if (actorRole == "Student" && attempt.StudentId != actorUserId)
                throw new UnauthorizedAccessException("You are not authorized to view answers for this attempt.");

            if (actorRole == "Instructor" && attempt.Exam?.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You are not authorized to view answers for this section.");

            var answers = await db.StudentAnswers
                .AsNoTracking()
                .Where(a => a.ExamAttemptId == attemptId)
                .ToListAsync();

            if (actorRole == "Student" && (!attempt.IsSubmitted || attempt.Exam?.HoldGrades != false))
            {
                return answers.Select(MapPending);
            }

            return answers.Select(MapToDisplayDto);
        }

        private static DisplayStudentAnswerDto MapPending(StudentAnswer a) => new()
        {
            Id = a.Id,
            ExamAttemptId = a.ExamAttemptId,
            QuestionId = a.QuestionId,
            Revision=a.Revision, SelectedAnswer = a.SelectedAnswer
        };

        private static DisplayStudentAnswerDto MapToDisplayDto(StudentAnswer a) => new()
        {
            Id = a.Id,
            ExamAttemptId = a.ExamAttemptId,
            QuestionId = a.QuestionId,
            Revision=a.Revision, SelectedAnswer = a.SelectedAnswer,
            IsCorrect = a.IsCorrect,
            EarnedMarks = a.EarnedMarks
        };
    }
}