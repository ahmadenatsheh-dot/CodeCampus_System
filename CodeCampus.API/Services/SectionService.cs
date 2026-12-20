using CodeCampus.API.DTOs;
using CodeCampus.API.Models;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services
{
    public class SectionService : ISectionService
    {
        private readonly AppDbContext db;

        public SectionService(AppDbContext db)
        {
            this.db = db;
        }

        public async Task<DisplaySectionDto> CreateSectionAsync(CreateSectionDto createSectionDto, int actorUserId, bool isAdmin)
        {
            int targetInstructorId;
            if (isAdmin)
            {
                if (!createSectionDto.InstructorId.HasValue || createSectionDto.InstructorId.Value <= 0)
                    throw new ArgumentException("InstructorId is required when creating a section as Admin.");

                targetInstructorId = createSectionDto.InstructorId.Value;
            }
            else
            {
                // تجاهل أي InstructorId قادم من الطلب واعتماد هوية المدرّس من التوكن
                targetInstructorId = actorUserId;
            }

            bool courseExists = await db.Courses.AnyAsync(c => c.Id == createSectionDto.CourseId);
            if (!courseExists)
                throw new KeyNotFoundException($"Course with ID '{createSectionDto.CourseId}' was not found.");

            var targetSemester = await db.Semesters.FirstOrDefaultAsync(s => s.Id == createSectionDto.SemesterId);
            if (targetSemester == null)
                throw new KeyNotFoundException($"Semester with ID '{createSectionDto.SemesterId}' was not found.");
            if (!targetSemester.IsActive)
                throw new InvalidOperationException("New sections can only be created in the automatically active semester.");

            bool instructorExists = await db.Instructors.AnyAsync(i => i.Id == targetInstructorId);
            if (!instructorExists)
                throw new KeyNotFoundException($"Instructor with ID '{targetInstructorId}' was not found.");

            bool sectionExists = await db.Sections.AnyAsync(s =>
                s.SectionNumber == createSectionDto.SectionNumber &&
                s.CourseId == createSectionDto.CourseId &&
                s.SemesterId == createSectionDto.SemesterId);

            if (sectionExists)
                throw new InvalidOperationException("Section already exists for this course and semester.");

            var section = new Section(
                createSectionDto.CourseId,
                createSectionDto.SemesterId,
                targetInstructorId,
                createSectionDto.SectionNumber,
                createSectionDto.MaxCapacity
            );

            db.Sections.Add(section);
            await db.SaveChangesAsync();

            // يظهر JoinCode للأدمن والمدرّس
            return MapToDisplayDto(section, includeJoinCode: true);
        }

        public async Task<DisplaySectionDto?> UpdateSectionAsync(int sectionId, UpdateSectionDto updateSectionDto, int actorUserId, bool isAdmin)
        {
            var section = await db.Sections.FirstOrDefaultAsync(s => s.Id == sectionId);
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

            section.SectionNumber = updateSectionDto.SectionNumber;
            section.MaxCapacity = updateSectionDto.MaxCapacity;

            await db.SaveChangesAsync();

            // يظهر JoinCode للأدمن والمدرّس
            return MapToDisplayDto(section, includeJoinCode: true);
        }

        public async Task<bool> ActivateSectionAsync(int sectionId, int actorUserId, bool isAdmin)
        {
            var section = await db.Sections.FirstOrDefaultAsync(s => s.Id == sectionId);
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
            var section = await db.Sections.FirstOrDefaultAsync(s => s.Id == sectionId);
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
            var section = await db.Sections.FirstOrDefaultAsync(s => s.Id == sectionId);
            if (section == null)
                return false;

            if (!isAdmin && section.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only delete your own sections.");

            bool hasEnrollments = await db.Enrollments.AnyAsync(e => e.SectionId == sectionId);
            if (hasEnrollments)
                throw new InvalidOperationException("Cannot delete a section that has enrolled students.");

            bool hasExams = await db.Exams.AnyAsync(e => e.SectionId == sectionId);
            if (hasExams)
                throw new InvalidOperationException("Cannot delete a section that has associated exams.");

            db.Sections.Remove(section);
            await db.SaveChangesAsync();
            return true;
        }

        public async Task<DisplaySectionDto?> GetSectionByIdAsync(int sectionId, int actorUserId, string actorRole)
        {
            var section = await db.Sections
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == sectionId);

            if (section == null)
                return null;

            if (actorRole == "Student" &&
                (!section.IsActive || !await db.Semesters.AnyAsync(s => s.Id == section.SemesterId && s.IsActive)))
                return null;

            bool includeJoinCode = actorRole == "Admin" || (actorRole == "Instructor" && section.InstructorId == actorUserId);
            return MapToDisplayDto(section, includeJoinCode);
        }

        public async Task<DisplaySectionDto?> GetSectionByJoinCodeAsync(string joinCode, int actorUserId, string actorRole)
        {
            string normalizedCode = joinCode.Trim().ToUpperInvariant();
            var section = await db.Sections
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.JoinCode == normalizedCode);

            if (section == null)
                return null;

            if (actorRole == "Student" &&
                (!section.IsActive || !await db.Semesters.AnyAsync(s => s.Id == section.SemesterId && s.IsActive)))
                return null;

            bool includeJoinCode = actorRole == "Admin" || (actorRole == "Instructor" && section.InstructorId == actorUserId);
            return MapToDisplayDto(section, includeJoinCode);
        }

        public async Task<IEnumerable<DisplaySectionDto>> GetSectionsByCourseIdAsync(int courseId, int actorUserId, string actorRole, bool onlyActive = false)
        {
            if (actorRole == "Student")
                onlyActive = true;

            var sectionsQuery = db.Sections.AsNoTracking()
                .Where(s => s.CourseId == courseId && (!onlyActive || s.IsActive));
            if (actorRole == "Student")
                sectionsQuery = sectionsQuery.Where(s => s.Semester != null && s.Semester.IsActive);
            var sections = await sectionsQuery.ToListAsync();

            return sections.Select(s => MapToDisplayDto(
                s,
                actorRole == "Admin" || (actorRole == "Instructor" && s.InstructorId == actorUserId)));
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
            if (actorRole == "Student")
                onlyActive = true;

            var sections = await db.Sections
                .AsNoTracking()
                .Where(s => s.SemesterId == semesterId &&
                    (!onlyActive || s.IsActive) &&
                    (actorRole != "Student" || (s.IsActive && s.Semester != null && s.Semester.IsActive)))
                .ToListAsync();

            return sections.Select(s => MapToDisplayDto(
                s,
                actorRole == "Admin" || (actorRole == "Instructor" && s.InstructorId == actorUserId)));
        }

        private static DisplaySectionDto MapToDisplayDto(Section section, bool includeJoinCode)
        {
            return new DisplaySectionDto
            {
                Id = section.Id,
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