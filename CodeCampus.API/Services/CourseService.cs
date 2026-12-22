using CodeCampus.API.DTOs;
using CodeCampus.API.Models;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services
{
    public class CourseService : ICourseService
    {
        private readonly AppDbContext db;

        public CourseService(AppDbContext db)
        {
            this.db = db;
        }

        public async Task<DisplayCourseDto> CreateCourseAsync(CreateCourseDto dto, int? actor = null, bool admin = false)
        {
            string normalizedCode = dto.CourseCode.Trim().ToUpperInvariant();

            var owner = admin && !string.IsNullOrWhiteSpace(dto.InstructorKey)
                ? (await StaffLookup.Resolve(db, dto.InstructorKey)).Id : actor;
            if (!owner.HasValue) throw new ArgumentException("A course owner is required.");
            if (await db.Courses.AnyAsync(c => c.InstructorId == owner && c.CourseCode == normalizedCode))
                throw new InvalidOperationException("Course with code already exists for this instructor.");
            var course = new Course(dto.CourseName, normalizedCode, dto.CourseDescription) { InstructorId = owner };
            db.Courses.Add(course);
            await db.SaveChangesAsync();

            return MapToDisplayDto(course);
        }

        public async Task<DisplayCourseDto> UpdateCourseAsync(int courseId, UpdateCourseDto dto)
        {
            var course = await db.Courses
                .FirstOrDefaultAsync(c => c.Id == courseId);

            if (course == null)
                throw new KeyNotFoundException($"Course with code '{courseId}' was not found.");

            string newNormalizedCode = dto.CourseCode.Trim().ToUpperInvariant();

            // إذا تغيّر رقم الكورس نتأكد إن الرقم الجديد مش مستخدم لكورس تاني
            if (newNormalizedCode != course.CourseCode)
            {
                bool codeExists = await db.Courses
                    .AnyAsync(c => c.InstructorId == course.InstructorId && c.CourseCode == newNormalizedCode);

                if (codeExists)
                    throw new InvalidOperationException($"Another course with code '{newNormalizedCode}' already exists.");
            }

            course.CourseName = dto.CourseName;
            course.CourseCode = newNormalizedCode;
            course.CourseDescription = dto.CourseDescription;

            await db.SaveChangesAsync();

            return MapToDisplayDto(course);
        }

        public async Task<DisplayCourseDto?> GetCourseByIdAsync(int courseId)
        {
            var course = await db.Courses
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == courseId);

            return course == null ? null : MapToDisplayDto(course);
        }

        public async Task<IEnumerable<DisplayCourseDto>> GetAllCoursesAsync(bool onlyActive = false)
        {
            var query = db.Courses.AsNoTracking();

            if (onlyActive)
                query = query.Where(c => c.IsActive);

            var courses = await query
                .OrderBy(c => c.CourseCode)
                .ToListAsync();

            return courses.Select(MapToDisplayDto);
        }

        public async Task<bool> ActivateCourseAsync(int courseId)
        {
            var course = await db.Courses
                .FirstOrDefaultAsync(c => c.Id == courseId);

            if (course == null)
                return false;

            course.Activate();
            await db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeactivateCourseAsync(int courseId)
        {
            var course = await db.Courses
                .FirstOrDefaultAsync(c => c.Id == courseId);

            if (course == null)
                return false;

            course.Deactivate();
            await db.SaveChangesAsync();
            return true;
        }
        public async Task<bool> DeleteCourseAsync(int courseId)
        {
            var course = await db.Courses
                .FirstOrDefaultAsync(c => c.Id == courseId);

            if (course == null)
                return false;

            bool hasSections = await db.Sections.AnyAsync(s => s.CourseId == course.Id);
            if (hasSections)
                throw new InvalidOperationException("Cannot delete a course that has associated sections.");

            db.Courses.Remove(course);
            await db.SaveChangesAsync();
            return true;
        }
        private static DisplayCourseDto MapToDisplayDto(Course course)
        {
            return new DisplayCourseDto
            {
                Id = course.Id,
                CourseName = course.CourseName,
                CourseCode = course.CourseCode,
                CourseDescription = course.CourseDescription,
                IsActive = course.IsActive,
                CreatedAt = course.CreatedAt
            };
        }
    }
}