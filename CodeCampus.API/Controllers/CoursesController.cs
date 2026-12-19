using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class CoursesController : ControllerBase
    {
        private readonly ICourseService courseService;

        public CoursesController(ICourseService courseService)
        {
            this.courseService = courseService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] bool activeOnly = false)
        {
            var courses = await courseService.GetAllCoursesAsync(activeOnly);
            return Ok(courses);
        }

        [HttpGet("{courseCode}")]
        public async Task<IActionResult> GetByCourseCode(string courseCode)
        {
            var course = await courseService.GetCourseByCodeAsync(courseCode);
            if (course == null)
                return NotFound($"Course with code '{courseCode}' was not found.");

            return Ok(course);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> CreateCourse([FromBody] CreateCourseDto course)
        {
            var createdCourse = await courseService.CreateCourseAsync(course);
            return CreatedAtAction(nameof(GetByCourseCode), new { courseCode = createdCourse.CourseCode }, createdCourse);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{courseCode}")]
        public async Task<IActionResult> UpdateCourse(string courseCode, [FromBody] UpdateCourseDto course)
        {
            var updatedCourse = await courseService.UpdateCourseAsync(courseCode, course);
            return Ok(updatedCourse);
        }

        [Authorize(Roles = "Admin")]
        [HttpPatch("{courseCode}/activate")]
        public async Task<IActionResult> ActivateCourse(string courseCode)
        {
            bool result = await courseService.ActivateCourseAsync(courseCode);
            if (!result)
                return NotFound($"Course with code '{courseCode}' was not found.");

            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpPatch("{courseCode}/deactivate")]
        public async Task<IActionResult> DeactivateCourse(string courseCode)
        {
            bool result = await courseService.DeactivateCourseAsync(courseCode);
            if (!result)
                return NotFound($"Course with code '{courseCode}' was not found.");

            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{courseCode}")]
        public async Task<IActionResult> DeleteCourse(string courseCode)
        {
            bool result = await courseService.DeleteCourseAsync(courseCode);
            if (!result)
                return NotFound($"Course with code '{courseCode}' was not found.");

            return NoContent();
        }
    }
}