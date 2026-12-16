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

        public async Task<DisplayExamDto> CreateExamAsync(CreateExamDto examDto)
        {
            bool sectionExists = await db.Sections.AnyAsync(s => s.Id == examDto.SectionId);
            if (!sectionExists)
                throw new KeyNotFoundException($"Section with ID '{examDto.SectionId}' was not found.");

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

            db.Exams.Add(exam);
            await db.SaveChangesAsync();

            return MapToDisplayDto(exam);
        }

        public async Task<DisplayExamDto?> UpdateExamAsync(int examId, UpdateExamDto examDto)
        {
            var exam = await db.Exams.FirstOrDefaultAsync(e => e.Id == examId);
            if (exam == null)
                return null;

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

            await db.SaveChangesAsync();
            return MapToDisplayDto(exam);
        }

        public async Task<DisplayExamDto?> GetExamByTitleAsync(int sectionId, string title)
        {
            string normalizedTitle = title.Trim().ToLower();
            var exam = await db.Exams
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.SectionId == sectionId && e.Title.ToLower() == normalizedTitle);

            return exam == null ? null : MapToDisplayDto(exam);
        }
        public async Task<IEnumerable<DisplayExamDto>> GetAllExamsAsync(bool onlyVisible = false)
        {
            var query = db.Exams.AsNoTracking().AsQueryable();

            if (onlyVisible)
            {
                query = query.Where(e => e.Status == ExamStatus.Published || e.Status == ExamStatus.Closed);
            }

            var exams = await query
                .OrderByDescending(e => e.StartTime)
                .ToListAsync();

            return exams.Select(MapToDisplayDto);
        }
        public async Task<DisplayExamDto?> GetExamByIdAsync(int examId)
        {
            var exam = await db.Exams
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == examId);

            return exam == null ? null : MapToDisplayDto(exam);
        }

        public async Task<IEnumerable<DisplayExamDto>> GetExamsBySectionIdAsync(int sectionId, bool onlyVisible = false)
        {
            var query = db.Exams
                .AsNoTracking()
                .Where(e => e.SectionId == sectionId);

            if (onlyVisible)
            {
                query = query.Where(e => e.Status == ExamStatus.Published || e.Status == ExamStatus.Closed);
            }

            var exams = await query
                .OrderBy(e => e.StartTime)
                .ToListAsync();

            return exams.Select(MapToDisplayDto);
        }

        public async Task<bool> PublishExamAsync(int examId)
        {
            var exam = await db.Exams
                .Include(e => e.Questions)
                .FirstOrDefaultAsync(e => e.Id == examId);

            if (exam == null)
                return false;

            if (!exam.Questions.Any())
                throw new InvalidOperationException("Cannot publish an exam with no questions.");

            exam.Publish();
            await db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> CloseExamAsync(int examId)
        {
            var exam = await db.Exams.FirstOrDefaultAsync(e => e.Id == examId);
            if (exam == null)
                return false;

            exam.Close();
            await db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteExamAsync(int examId)
        {
            var exam = await db.Exams
                .Include(e => e.Attempts)
                .Include(e => e.Questions)
                .FirstOrDefaultAsync(e => e.Id == examId);

            if (exam == null)
                return false;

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
                MaxAllowedViolations = exam.MaxAllowedViolations,
                Status = exam.Status,
                IsUpcoming = exam.IsUpcoming,
                IsExpired = exam.IsExpired,
                CanStartNewAttempt = exam.CanStartNewAttempt
            };
        }
    }
}