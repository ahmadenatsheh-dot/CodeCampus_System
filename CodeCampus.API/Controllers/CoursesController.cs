using CodeCampus.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using CodeCampus.API.DTOs;
namespace CodeCampus.API.Controllers
{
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
        public async Task<IActionResult> GetByCourseCode(String courseCode)
        {
            var course = await courseService.GetCourseByCodeAsync(courseCode);
            if (course == null)
            {
                return NotFound($"Course with code '{courseCode}' was not found.");
            }
            return Ok(course);
        }

        [HttpPost]
        public async Task<IActionResult> CreateCourse([FromBody] CreateCourseDto course)
        {
            try
            {
                var createdCourse = await courseService.CreateCourseAsync(course);
                return CreatedAtAction(nameof(GetByCourseCode), new { courseCode = createdCourse.CourseCode }, createdCourse);
            }
            catch(InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
            catch(ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{courseCode}")]
        public async Task<IActionResult> UpdateCourse(string courseCode, [FromBody] UpdateCourseDto course)
        {
            try
            {
                var updatedCourse = await courseService.UpdateCourseAsync(courseCode, course);
                return Ok(updatedCourse);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPatch("{courseCode}/activate")]
        public async Task<IActionResult> ActivateCourse(string courseCode)
        {
            bool result = await courseService.ActivateCourseAsync(courseCode);
            if (!result)
            {
                return NotFound($"Course with code '{courseCode}' was not found.");
            }
            return NoContent();
        }
        [HttpPatch("{courseCode}/deactivate")]
        public async Task<IActionResult> DeactivateCourse(string courseCode)
        {
            bool result = await courseService.DeactivateCourseAsync(courseCode);
            if (!result)
            {
                return NotFound($"Course with code '{courseCode}' was not found.");
            }
            return NoContent();
        }
        [HttpDelete("{courseCode}")]
        public async Task<IActionResult> DeleteCourse(string courseCode)
        {
            try
            {
                bool result = await courseService.DeleteCourseAsync(courseCode);
                if (!result)
                    return NotFound($"Course with code '{courseCode}' was not found.");

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

    }
}
