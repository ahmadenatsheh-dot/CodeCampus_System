using CodeCampus.API.DTOs;
using CodeCampus.API.Enums;
using CodeCampus.API.Models;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services
{
    public class ExamService : IExamService
    {
        private readonly AppDbContext db;

        public ExamService(AppDbContext db)
        {
            this.db = db;
        }

        public async Task<DisplayExamDto> CreateExamAsync(CreateExamDto examDto, int actorUserId, bool isAdmin)
        {
            var section = await db.Sections.FirstOrDefaultAsync(s => s.Id == examDto.SectionId);
            if (section == null)
                throw new KeyNotFoundException($"Section with ID '{examDto.SectionId}' was not found.");

            if (!isAdmin && section.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only create exams for your own sections.");

            if(!section.IsActive||!await db.Semesters.AnyAsync(x=>x.Id==section.SemesterId&&x.IsActive&&x.EndDate>DateTime.UtcNow)) throw new InvalidOperationException("Inactive semester.");
            string normalizedTitle = examDto.Title.Trim();
            bool titleExists = await db.Exams.AnyAsync(e =>
                e.SectionId == examDto.SectionId &&
                e.Title.ToLower() == normalizedTitle.ToLower());

            if (titleExists)
                throw new InvalidOperationException($"An exam with the title '{normalizedTitle}' already exists for section ID {examDto.SectionId}.");

            DateTime startUtc = NormalizeToUtc(examDto.StartTime);
            DateTime? endUtc = examDto.EndTime.HasValue
                ? NormalizeToUtc(examDto.EndTime.Value)
                : null;

            var exam = new Exam(
                examDto.SectionId,
                normalizedTitle,
                examDto.DurationInMinutes,
                startUtc,
                endUtc,
                examDto.MaxAttempts,
                examDto.MaxAllowedViolations
            );

            exam.HoldGrades = examDto.HoldGrades;
            exam.SchedulePublication(examDto.PublishAt.HasValue ? NormalizeToUtc(examDto.PublishAt.Value) : null);
            await using var tx=await db.Database.BeginTransactionAsync();
            var targets=await db.ValidateTargets(exam.SectionId,examDto.AdditionalSections);
            db.Exams.Add(exam);
            await db.SaveChangesAsync();
            await db.Link(true,exam.Id,targets);
            await tx.CommitAsync();

            return MapToDisplayDto(exam);
        }

        public async Task<DisplayExamDto?> UpdateExamAsync(int examId, UpdateExamDto examDto, int actorUserId, bool isAdmin)
        {
            // Serialize changing/cancelling a schedule with the publication worker.
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Exams WHERE Id={examId} FOR UPDATE");
            var exam = await db.Exams
                .Include(e => e.Section)
                .FirstOrDefaultAsync(e => e.Id == examId);

            if (exam == null)
                return null;

            if (!isAdmin && exam.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only update exams in your own sections.");

            if(!exam.Section!.IsActive||!await db.Semesters.AnyAsync(x=>x.Id==exam.Section!.SemesterId&&x.IsActive&&x.EndDate>DateTime.UtcNow)) throw new InvalidOperationException("Inactive semester.");
            string normalizedTitle = examDto.Title.Trim();
            bool titleExists = await db.Exams.AnyAsync(e =>
                e.SectionId == exam.SectionId &&
                e.Id != examId &&
                e.Title.ToLower() == normalizedTitle.ToLower());

            if (titleExists)
                throw new InvalidOperationException($"An exam with the title '{normalizedTitle}' already exists for section ID {exam.SectionId}.");

            DateTime startUtc = NormalizeToUtc(examDto.StartTime);
            DateTime? endUtc = examDto.EndTime.HasValue
                ? NormalizeToUtc(examDto.EndTime.Value)
                : null;

            exam.SetTitle(normalizedTitle);
            exam.HoldGrades = examDto.HoldGrades;
            exam.SetMaxAttempts(examDto.MaxAttempts);
            exam.SetMaxAllowedViolations(examDto.MaxAllowedViolations);

            if (examDto.DurationInMinutes < exam.DurationInMinutes)
            {
                exam.SetDuration(examDto.DurationInMinutes);
                exam.SetSchedule(startUtc, endUtc);
            }
            else
            {
                exam.SetSchedule(startUtc, endUtc);
                exam.SetDuration(examDto.DurationInMinutes);
            }

            exam.SchedulePublication(examDto.PublishAt.HasValue ? NormalizeToUtc(examDto.PublishAt.Value) : null);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return MapToDisplayDto(exam);
        }

        public async Task<StudentExamDto?> GetExamByTitleAsync(int sectionId, string title, int actorUserId, string actorRole)
        {
            if (actorRole == "Student") await PublicationWorker.PublishDueAsync(db);
            var section = await db.Sections
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == sectionId);

            if (section == null)
                throw new KeyNotFoundException($"Section with ID '{sectionId}' was not found.");

            if (actorRole == "Instructor" && section.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only view exams in your own sections.");

            string normalizedTitle = title.Trim().ToLower();
            var match=db.Targets(true);var query = db.Exams
                .AsNoTracking()
                .Where(e => match.Any(x=>x.SectionId==sectionId&&x.ActivityId==e.Id) && e.Title.ToLower() == normalizedTitle);

            if (actorRole == "Student")
            {
                bool isEnrolled = await db.Enrollments.AnyAsync(e =>
                    e.StudentId == actorUserId &&
                    e.SectionId == sectionId &&
                    e.IsActive);

                if (!isEnrolled)
                    throw new UnauthorizedAccessException("You are not actively enrolled in this section.");

                bool semesterIsActive = await db.Semesters.AnyAsync(s => s.Id == section.SemesterId && s.IsActive);
                if (!section.IsActive || !semesterIsActive)
                    return null;

                query = query.Where(e => e.Status == ExamStatus.Published);
            }

            var retired=db.Retired("exam");var exam = await query.FirstOrDefaultAsync(e=>!retired.Contains(e.Id));
            if (exam == null)
                return null;

            if (actorRole is "Admin" or "Instructor")
                return MapToDisplayDto(exam);

            return MapToStudentDto(exam);
        }

        public async Task<IEnumerable<StudentExamDto>> GetAllExamsAsync(bool onlyVisible, int actorUserId, string actorRole)
        {
            if (actorRole == "Student") await PublicationWorker.PublishDueAsync(db);
            var retired=db.Retired("exam");
            var links=db.Targets(true);
            var query = db.Exams.AsNoTracking().Where(e=>e.Section!.Semester!.IsActive&&!retired.Contains(e.Id));

            if (actorRole == "Instructor")
            {
                query = query.Where(e => e.Section != null && e.Section.InstructorId == actorUserId);
            }
            else if (actorRole == "Student")
            {
                onlyVisible = true;
                query = query.Where(e =>
                    db.Enrollments.Any(en =>
                        en.StudentId == actorUserId &&
                        links.Any(x=>x.ActivityId==e.Id&&x.SectionId==en.SectionId)&&en.Section!.IsActive &&
                        en.IsActive) &&
                    e.Section != null && e.Section.IsActive &&
                    e.Section.Semester != null &&
                    e.Section.Semester.IsActive);
            }

            if (actorRole == "Student")
                query = StudentList(query);
            else if (onlyVisible)
                query = query.Where(e => e.Status == ExamStatus.Published);

            var exams = await query
                .OrderByDescending(e => e.StartTime)
                .ToListAsync();

            var ids=exams.Select(e=>e.Id).ToArray();
            var targets=(await links.Where(x=>ids.Contains(x.ActivityId)).ToListAsync()).ToLookup(x=>x.ActivityId,x=>x.SectionId);
            if(actorRole is "Admin" or "Instructor")
                return exams.Select(e=>MapToDisplayDto(e) with {SectionIds=targets[e.Id].ToArray()}).ToList();
            var mine=await db.Enrollments.Where(x=>x.StudentId==actorUserId&&x.IsActive&&x.Section!.IsActive).Select(x=>x.SectionId).ToListAsync();
            return exams.Where(e=>targets[e.Id].Any(x=>mine.Contains(x))).Select(e=>MapToStudentDto(e) with {SectionId=targets[e.Id].First(x=>mine.Contains(x))}).ToList();
        }

        public async Task<StudentExamDto?> GetExamByIdAsync(int examId, int actorUserId, string actorRole)
        {
            if (actorRole == "Student") await PublicationWorker.PublishDueAsync(db);
            var exam = await db.Exams
                .AsNoTracking()
                .Include(e => e.Section)
                .FirstOrDefaultAsync(e => e.Id == examId);

            if (exam == null)
                return null;

            if (actorRole == "Instructor" && exam.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only view exams in your own sections.");

            if (actorRole == "Student")
            {
                var linked=db.Targets(true).Where(x=>x.ActivityId==exam.Id).Select(x=>x.SectionId);
                bool isEnrolled = await db.Enrollments.AnyAsync(e =>
                    e.StudentId == actorUserId &&
                    linked.Contains(e.SectionId) && e.Section!.IsActive &&
                    e.IsActive);

                if (!isEnrolled)
                    throw new UnauthorizedAccessException("You are not actively enrolled in this exam's section.");

                bool semesterIsActive = await db.Sections
                    .Where(s => s.Id == exam.SectionId)
                    .AnyAsync(s => s.Semester != null && s.Semester.IsActive);
                if (exam.Section?.IsActive != true || !semesterIsActive || !exam.IsVisibleToStudents || await db.Retired("exam").ContainsAsync(exam.Id))
                    return null;
            }

            if (actorRole is "Admin" or "Instructor")
                return MapToDisplayDto(exam);

            return MapToStudentDto(exam);
        }

        public async Task<IEnumerable<StudentExamDto>> GetExamsBySectionIdAsync(int sectionId, bool onlyVisible, int actorUserId, string actorRole)
        {
            if (actorRole == "Student") await PublicationWorker.PublishDueAsync(db);
            var section = await db.Sections
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == sectionId);

            if (section == null)
                throw new KeyNotFoundException($"Section with ID '{sectionId}' was not found.");

            if (actorRole == "Instructor" && section.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only view exams in your own sections.");

            if (actorRole == "Student")
            {
                bool isEnrolled = await db.Enrollments.AnyAsync(e =>
                    e.StudentId == actorUserId &&
                    e.SectionId == sectionId &&
                    e.IsActive);

                if (!isEnrolled)
                    throw new UnauthorizedAccessException("You are not actively enrolled in this section.");

                bool semesterIsActive = await db.Semesters.AnyAsync(s =>
                    s.Sections.Any(section => section.Id == sectionId) && s.IsActive);
                if (!section.IsActive || !semesterIsActive)
                    return Array.Empty<StudentExamDto>();

                onlyVisible = true;
            }

            var related=db.Targets(true).Where(x=>x.SectionId==sectionId).Select(x=>x.ActivityId);
            var query=db.Exams.AsNoTracking().Where(e=>related.Contains(e.Id));

            if (actorRole == "Student")
                query = StudentList(query);
            else if (onlyVisible)
                query = query.Where(e => e.Status == ExamStatus.Published);

            var retired=db.Retired("exam");
            var exams = await query.Where(e=>!retired.Contains(e.Id))
                .OrderBy(e => e.StartTime)
                .ToListAsync();

            // قوائم منفصلة وملموسة حتى يُسلسل System.Text.Json حقل MaxAllowedViolations للأدمن والمدرّس فقط
            if (actorRole is "Admin" or "Instructor")
                return exams.Select(MapToDisplayDto).ToList();

            return exams.Select(e => MapToStudentDto(e) with { SectionId = sectionId }).ToList();
        }

        public async Task<bool> PublishExamAsync(int examId, int actorUserId, bool isAdmin)
        {
            await using var tx=await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Exams WHERE Id={examId} FOR UPDATE");
            var exam = await db.Exams
                .Include(e => e.Questions)
                .Include(e => e.Section)
                .FirstOrDefaultAsync(e => e.Id == examId);

            if (exam == null)
                return false;

            if (!isAdmin && exam.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only publish exams in your own sections.");

            if(!await db.Semesters.AnyAsync(s=>s.Id==exam.Section!.SemesterId&&s.IsActive&&s.EndDate>DateTime.UtcNow))throw new InvalidOperationException("Inactive semester.");
            if (!exam.Questions.Any())
                throw new InvalidOperationException("Cannot publish an exam with no questions.");

            exam.Publish();
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }

        public async Task<bool> CloseExamAsync(int examId, int actorUserId, bool isAdmin)
        {
            var exam = await db.Exams
                .Include(e => e.Section)
                .FirstOrDefaultAsync(e => e.Id == examId);

            if (exam == null)
                return false;

            if (!isAdmin && exam.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only close exams in your own sections.");

            exam.Close();
            await db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteExamAsync(int examId, int actorUserId, bool isAdmin)
        {
            var exam = await db.Exams
                .Include(e => e.Attempts)
                .Include(e => e.Questions)
                .Include(e => e.Section)
                .FirstOrDefaultAsync(e => e.Id == examId);

            if (exam == null)
                return false;

            if (!isAdmin && exam.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only delete exams in your own sections.");

            if (exam.Status != ExamStatus.Draft)
                throw new InvalidOperationException("Only draft exams can be deleted.");

            if (exam.Attempts.Any())
                throw new InvalidOperationException("Cannot delete an exam that already has student attempts.");

            if (exam.Questions.Any())
                db.Questions.RemoveRange(exam.Questions);

            db.Exams.Remove(exam);
            await db.SaveChangesAsync();
            return true;
        }

        private static DateTime NormalizeToUtc(DateTime dateTime)
        {
            return dateTime.Kind == DateTimeKind.Local
                ? dateTime.ToUniversalTime()
                : DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
        }

        // List metadata only. Detail, questions and attempts still require publication.
        private static IQueryable<Exam> StudentList(IQueryable<Exam> query)
        {
            var now = DateTime.UtcNow;
            return query.Where(e => e.Status == ExamStatus.Published ||
                (e.Status == ExamStatus.Draft && e.PublishAt.HasValue && e.PublishAt > now &&
                 e.Section!.IsActive && e.Section.Semester!.IsActive));
        }

        private static StudentExamDto MapToStudentDto(Exam exam)
        {
            return new StudentExamDto
            {
                Status = exam.Status,
                PublishAt = exam.PublishAt,
                Id = exam.Id,
                SectionId = exam.SectionId,
                Title = exam.Title,
                DurationInMinutes = exam.DurationInMinutes,
                StartTime = exam.StartTime,
                EndTime = exam.EndTime,
                MaxAttempts = exam.MaxAttempts,
                IsUpcoming = exam.PublishAt.HasValue || exam.IsUpcoming,
                IsExpired = exam.IsExpired,
                CanStartNewAttempt = exam.Status == ExamStatus.Published && exam.CanStartNewAttempt
            };
        }

        private static DisplayExamDto MapToDisplayDto(Exam exam)
        {
            return new DisplayExamDto
            {
                Id = exam.Id,
                SectionId = exam.SectionId,
                Title = exam.Title,
                DurationInMinutes = exam.DurationInMinutes,
                StartTime = exam.StartTime,
                EndTime = exam.EndTime,
                MaxAttempts = exam.MaxAttempts,
                PublishAt = exam.PublishAt,
                HoldGrades = exam.HoldGrades,
                Status = exam.Status,
                MaxAllowedViolations = exam.MaxAllowedViolations,
                IsUpcoming = exam.IsUpcoming,
                IsExpired = exam.IsExpired,
                CanStartNewAttempt = exam.CanStartNewAttempt
            };
        }
    }
}