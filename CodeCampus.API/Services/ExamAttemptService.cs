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
            // Serialize starts per student, even when there is no previous attempt to lock.
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT Id FROM Users WHERE Id = {studentId} FOR UPDATE");
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Exams WHERE Id={dto.ExamId} LOCK IN SHARE MODE");
            await db.Database.ExecuteSqlRawAsync("SELECT Id FROM TermControl WHERE Id=1 LOCK IN SHARE MODE");
            var now = DateTime.UtcNow;
            if(await db.Retired("exam").ContainsAsync(dto.ExamId))throw new InvalidOperationException("Activity archived.");
            var exam = await db.Exams.FirstOrDefaultAsync(e => e.Id == dto.ExamId &&
                e.Status == CodeCampus.API.Enums.ExamStatus.Published &&
                e.Section != null && e.Section.IsActive &&
                e.Section.Semester != null && e.Section.Semester.IsActive &&
                e.Section.Semester.StartDate <= now && e.Section.Semester.EndDate >= now);
            if (exam == null)
                throw new KeyNotFoundException($"Exam with ID '{dto.ExamId}' was not found.");

            bool studentExists = await db.Students.AnyAsync(s => s.Id == studentId && s.IsActive && (!s.Suspended || s.SuspendedUntil <= now));
            if (!studentExists)
                throw new KeyNotFoundException("Student account was not found.");

            var linked=db.Targets(true).Where(x=>x.ActivityId==exam.Id).Select(x=>x.SectionId);
            var origin=await db.Enrollments.Where(e=>e.StudentId==studentId&&e.IsActive&&e.Section!.IsActive&&linked.Contains(e.SectionId))
              .OrderBy(e=>e.Id).Select(e=>(int?)e.SectionId).FirstOrDefaultAsync();
            if(origin==null)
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

            var attempt = new ExamAttempt(exam, studentId, previousAttempts + 1){OriginSection=origin};
            db.ExamAttempts.Add(attempt);
            await db.SaveChangesAsync();
            await VersionStore.Attach(db,exam,attempt);
            await tx.CommitAsync();

            return MapToStudentDto(attempt);
        }

        public async Task<StudentExamAttemptDto?> RecordViolationAsync(int attemptId, int studentId, ViolationType type, Guid? eventKey = null)
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            await AttemptLock.AcquireAsync(db, attemptId);
            var attempt = await db.ExamAttempts.Include(a => a.Exam).FirstOrDefaultAsync(a => a.Id == attemptId);
            if (attempt == null)
                return null;

            if (attempt.StudentId != studentId)
                throw new UnauthorizedAccessException("You are not authorized to modify this exam attempt.");

            if (attempt.IsClosed || (eventKey.HasValue && await db.ExamEvents.AnyAsync(e=>e.AttemptId==attemptId && e.EventKey==eventKey)))
                return MapToStudentDto(attempt);
            db.ExamEvents.Add(new ExamEvent { AttemptId=attemptId, Kind=type, OccurredAt=DateTime.UtcNow, EventKey=eventKey });
            bool wasSubmitted = attempt.IsSubmitted;
            attempt.RegisterViolation(type);

            if (!wasSubmitted && attempt.IsSubmitted)
            {
                var answers = await db.StudentAnswers
                    .Where(a => a.ExamAttemptId == attemptId)
                    .ToListAsync();

                attempt.RecalculateTotalScore(answers);
                await db.Write("attempt",attempt.Id,"limit",null,null,attempt.TotalScore);
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return MapToStudentDto(attempt);
        }

        public async Task<StudentExamAttemptDto?> SubmitAttemptAsync(int attemptId, int studentId)
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            await AttemptLock.AcquireAsync(db, attemptId);
            var attempt = await db.ExamAttempts.Include(a => a.Exam).FirstOrDefaultAsync(a => a.Id == attemptId);
            if (attempt == null)
                return null;

            if (attempt.StudentId != studentId)
                throw new UnauthorizedAccessException("You are not authorized to submit this exam attempt.");

            if (attempt.IsSubmitted)
                return MapToStudentDto(attempt);

            double totalScore = await db.StudentAnswers
                .Where(a => a.ExamAttemptId == attemptId)
                .SumAsync(a => a.EarnedMarks ?? 0);

            attempt.Submit(totalScore);
            if(await db.StudentAnswers.AnyAsync(x=>x.ExamAttemptId==attemptId&&x.EarnedMarks==null))attempt.AwaitGrading();
            await db.Write("attempt",attempt.Id,attempt.IsTimeExpired?"expired":"submitted",null,null,attempt.TotalScore);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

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
            return await db.ExamAttempts.AsNoTracking()
                .Where(a => a.StudentId == studentId && (!a.IsSubmitted || a.Exam!.Section!.Semester!.IsActive))
                .OrderByDescending(a => a.StartedAt)
                .Select(a => new StudentExamAttemptDto {
                    Id = a.Id, ExamId = a.ExamId, AttemptNumber = a.AttemptNumber,
                    StartedAt = a.StartedAt, ExpiresAt = a.ExpiresAt, SubmittedAt = a.SubmittedAt,
                    IsSubmitted = a.IsSubmitted,
                    TotalScore = a.IsSubmitted && !a.Exam!.HoldGrades ? a.TotalScore : null,
                    Points = a.IsSubmitted && !a.Exam!.HoldGrades
                        ? a.Exam.Questions.Sum(q => (double?)q.Marks) : null
                }).ToListAsync();
        }

        private static StudentExamAttemptDto MapToStudentDto(ExamAttempt a) => new()
        {
            Id = a.Id,
            ExamId = a.ExamId,
            AttemptNumber = a.AttemptNumber,
            StartedAt = a.StartedAt,
            ExpiresAt = a.ExpiresAt,
            SubmittedAt = a.SubmittedAt,
            TotalScore = a.IsSubmitted && a.Exam?.HoldGrades == false ? a.TotalScore : null,
            IsSubmitted = a.IsSubmitted
        };

        private static DisplayExamAttemptDto MapToDisplayDto(ExamAttempt a) => new()
        {
            Id = a.Id,
            ExamId = a.ExamId,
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