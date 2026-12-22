using CodeCampus.API.DTOs;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using webapi_new;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
    [Authorize(Roles = "Admin,Instructor")]
    [Route("api/[controller]")]
    [ApiController]
    public class CoursesController : ControllerBase
    {
        private readonly ICourseService courseService;

        private readonly AppDbContext db;
        private int Actor => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private bool Admin => User.IsInRole("Admin");
        public CoursesController(ICourseService courseService, AppDbContext db)
        {
            this.courseService = courseService; this.db = db;
        }

        [HttpGet("page")]
        public async Task<IActionResult> Page(int page=1,string? q=null,bool mine=false)
        {
            var actor=Actor;var own=!Admin||mine;
            var query=db.Courses.AsNoTracking().Where(c=>!own||c.InstructorId==actor);
            if(!string.IsNullOrWhiteSpace(q))query=query.Where(c=>c.CourseName.Contains(q)||c.CourseCode.StartsWith(q)||c.Owner!.FullName.StartsWith(q));
            return Ok(await query.OrderBy(c=>c.CourseName).ThenBy(c=>c.Id).Select(c=>new{
                c.Id,c.CourseName,c.CourseCode,c.CourseDescription,c.IsActive,ownerName=c.Owner!.FullName,
                count=c.Sections.Count(s=>s.Semester!.IsActive),mine=c.InstructorId==actor,canManage=true,canTeach=true}).Slice(page,default));
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] bool activeOnly = false)
        {
            var uid = Actor;
            var admin = Admin;
            return Ok(await db.Courses.AsNoTracking().Where(c => (admin || c.InstructorId == uid) && (!activeOnly || c.IsActive))
                .OrderBy(c => c.CourseName).Select(c => new {
                    c.Id, c.CourseName, c.CourseCode, c.CourseDescription, c.IsActive, c.CreatedAt,
                    ownerName = c.Owner == null ? null : c.Owner.FullName,
                    mine = c.InstructorId == uid, canManage = admin || c.InstructorId == uid, canTeach = admin || c.InstructorId == uid
                }).ToListAsync());
        }

        [HttpGet("by-id/{courseId:int}")]
        public async Task<IActionResult> GetByCourseId(int courseId)
        {
            if(!Admin && !await db.Courses.AnyAsync(c=>c.Id==courseId && c.InstructorId==Actor))return NotFound();
            var course = await courseService.GetCourseByIdAsync(courseId);
            if (course == null)
                return NotFound();

            return Ok(course);
        }

        [HttpPost]
        public async Task<IActionResult> CreateCourse([FromBody] CreateCourseDto course)
        {
            var createdCourse = await courseService.CreateCourseAsync(course, Actor, Admin);
            return CreatedAtAction(nameof(GetByCourseId), new { courseId = createdCourse.Id }, createdCourse);
        }

        [HttpPut("by-id/{courseId:int}")]
        public async Task<IActionResult> UpdateCourse(int courseId, [FromBody] UpdateCourseDto course)
        {
            if(!Admin&&!await db.Courses.AnyAsync(c=>c.Id==courseId&&c.InstructorId==Actor))return NotFound();
            var updatedCourse = await courseService.UpdateCourseAsync(courseId, course);
            return Ok(updatedCourse);
        }

        [Authorize(Roles = "Admin")]
        [HttpPatch("by-id/{courseId:int}/activate")]
        public async Task<IActionResult> ActivateCourse(int courseId)
        {
            bool result = await courseService.ActivateCourseAsync(courseId);
            if (!result)
                return NotFound();

            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpPatch("by-id/{courseId:int}/deactivate")]
        public async Task<IActionResult> DeactivateCourse(int courseId)
        {
            bool result = await courseService.DeactivateCourseAsync(courseId);
            if (!result)
                return NotFound();

            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("by-id/{courseId:int}")]
        public async Task<IActionResult> DeleteCourse(int courseId)
        {
            bool result = await courseService.DeleteCourseAsync(courseId);
            if (!result)
                return NotFound();

            return NoContent();
        }
    }
}