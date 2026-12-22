using CodeCampus.API.DTOs;
using CodeCampus.API.Models;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services
{
    public class SectionService : ISectionService
    {
        private readonly AppDbContext db;

        private readonly ISemesterService semesters;

        public SectionService(AppDbContext db, ISemesterService semesters)
        {
            this.db = db;
            this.semesters = semesters;
        }

        public async Task<DisplaySectionDto> CreateSectionAsync(CreateSectionDto createSectionDto, int actorUserId, bool isAdmin)
        {
            var targetInstructorId = actorUserId;
            if (isAdmin && !string.IsNullOrWhiteSpace(createSectionDto.InstructorKey))
                targetInstructorId = (await StaffLookup.Resolve(db, createSectionDto.InstructorKey)).Id;
            else if (isAdmin && createSectionDto.InstructorId is int other && other != actorUserId)
            {
                if (!await db.Instructors.AnyAsync(i => i.Id == other && i.IsActive && i.IsEmailConfirmed))
                    throw new ArgumentException("Instructor not found.");
                targetInstructorId = other;
            }

            var course = await db.Courses
                .FirstOrDefaultAsync(c => c.Id == createSectionDto.CourseId && c.IsActive)
                ?? throw new ArgumentException("Select an active course.");
            if (!isAdmin && course.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("Instructor not assigned to this course.");
            var targetSemester = await semesters.SynchronizeCurrentSemesterAsync();
            if(!targetSemester.IsCurrentlyOpen) throw new InvalidOperationException("No active semester.");
            await using var creating=await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("SELECT Id FROM TermControl WHERE Id=1 LOCK IN SHARE MODE");
            if(!await db.Semesters.AnyAsync(x=>x.IsActive&&x.Id==targetSemester.Id))throw new InvalidOperationException("Semester changed.");

            bool sectionExists = await db.Sections.AnyAsync(s =>
                s.SectionNumber == createSectionDto.SectionNumber &&
                s.CourseId == createSectionDto.CourseId &&
                s.SemesterId == targetSemester.Id);

            if (sectionExists)
                throw new InvalidOperationException("Section already exists for this course and semester.");

            var section = new Section(
                createSectionDto.CourseId,
                targetSemester.Id,
                targetInstructorId,
                createSectionDto.SectionNumber,
                createSectionDto.MaxCapacity
            );

            section.DisplayName = string.IsNullOrWhiteSpace(createSectionDto.DisplayName) ? null : createSectionDto.DisplayName.Trim();
            db.Sections.Add(section);
            await db.SaveChangesAsync();

            await creating.CommitAsync();
            return MapToDisplayDto(section, includeJoinCode: !isAdmin && section.InstructorId == actorUserId);
        }

        public async Task<DisplaySectionDto?> UpdateSectionAsync(int sectionId, UpdateSectionDto updateSectionDto, int actorUserId, bool isAdmin)
        {
            var section = await db.Sections.FirstOrDefaultAsync(s => s.Id == sectionId && s.Semester!.IsActive);
            if (section == null)
                return null;

            if (!isAdmin && section.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only update your own sections.");

            bool numberExists = await db.Sections.AnyAsync(s =>
                s.Id != sectionId &&
                s.CourseId == section.CourseId &&
                s.SemesterId == section.SemesterId &&
                s.SectionNumber == updateSectionDto.SectionNumber);

            if (numberExists)
                throw new InvalidOperationException($"Section number '{updateSectionDto.SectionNumber}' already exists for this course and semester.");

            if (updateSectionDto.MaxCapacity is int capacity && capacity < await db.Enrollments.CountAsync(e => e.SectionId == sectionId && e.IsActive))
                throw new ArgumentException("Capacity is below current enrollment.");
            section.DisplayName = string.IsNullOrWhiteSpace(updateSectionDto.DisplayName) ? null : updateSectionDto.DisplayName.Trim();
            section.SectionNumber = updateSectionDto.SectionNumber;
            section.MaxCapacity = updateSectionDto.MaxCapacity;

            await db.SaveChangesAsync();

            return MapToDisplayDto(section, includeJoinCode: !isAdmin && section.InstructorId == actorUserId);
        }

        public async Task<bool> ActivateSectionAsync(int sectionId, int actorUserId, bool isAdmin)
        {
            var section = await db.Sections.FirstOrDefaultAsync(s => s.Id == sectionId && s.Semester!.IsActive);
            if (section == null)
                return false;

            if (!isAdmin && section.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only activate your own sections.");

            section.IsActive = true;
            await db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeactivateSectionAsync(int sectionId, int actorUserId, bool isAdmin)
        {
            var section = await db.Sections.FirstOrDefaultAsync(s => s.Id == sectionId && s.Semester!.IsActive);
            if (section == null)
                return false;

            if (!isAdmin && section.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only deactivate your own sections.");

            section.IsActive = false;
            await db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteSectionAsync(int sectionId, int actorUserId, bool isAdmin)
        {
            var section = await db.Sections.FirstOrDefaultAsync(s => s.Id == sectionId && s.Semester!.IsActive);
            if (section == null)
                return false;

            if (!isAdmin && section.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only delete your own sections.");

            bool hasEnrollments = await db.Enrollments.AnyAsync(e => e.SectionId == sectionId);
            if (hasEnrollments)
                throw new InvalidOperationException("Cannot delete a section that has enrolled students.");

            bool hasExams = await db.Exams.AnyAsync(e => e.SectionId == sectionId);
            if (hasExams||await db.Assignments.AnyAsync(x=>x.SectionId==sectionId)||await db.Targets(true).AnyAsync(x=>x.SectionId==sectionId)||await db.Targets(false).AnyAsync(x=>x.SectionId==sectionId))
                throw new InvalidOperationException("Cannot delete a section that has associated exams.");

            db.Sections.Remove(section);
            await db.SaveChangesAsync();
            return true;
        }

        private IQueryable<Section> VisibleSections(int userId, string role)
        {
            var query = db.Sections.AsNoTracking();
            return role switch
            {
                "Admin" => query,
                "Instructor" => query.Where(s => s.InstructorId == userId),
                "Student" => query.Where(s => s.IsActive && s.Semester!.IsActive &&
                    s.Enrollments.Any(e => e.IsActive && e.StudentId == userId)),
                _ => query.Where(s => false)
            };
        }

        public async Task<DisplaySectionDto?> GetSectionByIdAsync(int sectionId, int actorUserId, string actorRole)
        {
            var section = await VisibleSections(actorUserId, actorRole)
                .FirstOrDefaultAsync(s => s.Id == sectionId);

            if (section == null)
                return null;

            bool includeJoinCode = (actorRole == "Instructor" && section.InstructorId == actorUserId);
            return MapToDisplayDto(section, includeJoinCode);
        }

        public async Task<DisplaySectionDto?> GetSectionByJoinCodeAsync(string joinCode, int actorUserId, string actorRole)
        {
            string normalizedCode = joinCode.Trim().ToUpperInvariant();
            var section = await VisibleSections(actorUserId, actorRole)
                .FirstOrDefaultAsync(s => s.JoinCode == normalizedCode);

            if (section == null)
                return null;

            bool includeJoinCode = (actorRole == "Instructor" && section.InstructorId == actorUserId);
            return MapToDisplayDto(section, includeJoinCode);
        }

        public async Task<IEnumerable<DisplaySectionDto>> GetSectionsByCourseIdAsync(int courseId, int actorUserId, string actorRole, bool onlyActive = false)
        {
            if (actorRole == "Student")
                onlyActive = true;

            var sectionsQuery = VisibleSections(actorUserId, actorRole)
                .Where(s => s.CourseId == courseId && (!onlyActive || s.IsActive));
            var sections = await sectionsQuery.ToListAsync();

            return sections.Select(s => MapToDisplayDto(
                s,
                (actorRole == "Instructor" && s.InstructorId == actorUserId)));
        }

        public async Task<IEnumerable<DisplaySectionDto>> GetSectionsByInstructorIdAsync(int instructorId, bool onlyActive = false, bool includeJoinCode = false)
        {
            var sections = await db.Sections
                .AsNoTracking()
                .Where(s => s.InstructorId == instructorId && (!onlyActive || s.IsActive))
                .ToListAsync();

            return sections.Select(s => MapToDisplayDto(s, includeJoinCode));
        }

        public async Task<IEnumerable<DisplaySectionDto>> GetSectionsBySemesterIdAsync(int semesterId, int actorUserId, string actorRole, bool onlyActive = false)
        {
            var sections = await VisibleSections(actorUserId, actorRole)
                .Where(s => s.SemesterId == semesterId && (!onlyActive || s.IsActive))
                .ToListAsync();

            return sections.Select(s => MapToDisplayDto(
                s,
                (actorRole == "Instructor" && s.InstructorId == actorUserId)));
        }

        private static DisplaySectionDto MapToDisplayDto(Section section, bool includeJoinCode)
        {
            return new DisplaySectionDto
            {
                Id = section.Id, DisplayName = section.DisplayName,
                CourseId = section.CourseId,
                SemesterId = section.SemesterId,
                SectionNumber = section.SectionNumber,
                MaxCapacity = section.MaxCapacity,
                JoinCode = includeJoinCode ? section.JoinCode : null,
                IsActive = section.IsActive,
                CreatedAt = section.CreatedAt
            };
        }
    }
}