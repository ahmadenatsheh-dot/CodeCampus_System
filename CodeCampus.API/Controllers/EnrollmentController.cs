using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EnrollmentController : ControllerBase
    {
        private readonly IEnrollmentService enrollmentService;

        public EnrollmentController(IEnrollmentService enrollmentService)
        {
            this.enrollmentService = enrollmentService;
        }

        [HttpGet("{enrollmentId:int}")]
        public async Task<IActionResult> GetEnrollment(int enrollmentId)
        {
            var enrollment = await enrollmentService.GetEnrollmentByIdAsync(enrollmentId);
            if (enrollment == null)
                return NotFound(new { message = $"Enrollment with ID '{enrollmentId}' was not found." });

            return Ok(enrollment);
        }

        [HttpGet("student/{studentId:int}")]
        public async Task<IActionResult> GetEnrollmentsByStudentId(int studentId)
        {
            var enrollments = await enrollmentService.GetEnrollmentsByStudentIdAsync(studentId);
            return Ok(enrollments);
        }

        [HttpGet("section/{sectionId:int}")]
        public async Task<IActionResult> GetEnrollmentsBySectionId(int sectionId)
        {
            var enrollments = await enrollmentService.GetEnrollmentsBySectionIdAsync(sectionId);
            return Ok(enrollments);
        }

        [HttpPost]
        public async Task<IActionResult> CreateEnrollment([FromBody] CreateEnrollmentDto createDto)
        {
            try
            {
                var enrollment = await enrollmentService.CreateEnrollmentAsync(createDto);
                return CreatedAtAction(nameof(GetEnrollment), new { enrollmentId = enrollment.Id }, enrollment);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpPost("join")]
        public async Task<IActionResult> EnrollByJoinCode([FromBody] EnrollByJoinCodeDto enrollDto)
        {
            try
            {
                var result = await enrollmentService.EnrollByJoinCodeAsync(enrollDto);
                return CreatedAtAction(nameof(GetEnrollment), new { enrollmentId = result.Id }, result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpPatch("{enrollmentId:int}/transfer")]
        public async Task<IActionResult> TransferEnrollment(int enrollmentId, [FromBody] UpdateEnrollmentDto updateEnrollmentDto)
        {
            try
            {
                var updatedEnrollment = await enrollmentService.UpdateEnrollmentAsync(enrollmentId, updateEnrollmentDto);
                if (updatedEnrollment == null)
                    return NotFound(new { message = $"Enrollment with ID '{enrollmentId}' was not found." });

                return Ok(updatedEnrollment);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpDelete("{enrollmentId:int}")]
        public async Task<IActionResult> DeleteEnrollment(int enrollmentId)
        {
            bool deleted = await enrollmentService.DeleteEnrollmentAsync(enrollmentId);
            if (!deleted)
                return NotFound(new { message = $"Enrollment with ID '{enrollmentId}' was not found." });

            return NoContent();
        }
    }
}