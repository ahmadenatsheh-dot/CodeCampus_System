using System.Security.Claims;
using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ExamController : ControllerBase
    {
        private readonly IExamService examService;

        public ExamController(IExamService examService)
        {
            this.examService = examService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllExams([FromQuery] bool visibleOnly = false)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            string role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var exams = await examService.GetAllExamsAsync(visibleOnly, userId, role);
            return Ok(exams);
        }

        [HttpGet("{examId:int}")]
        public async Task<IActionResult> GetExamById(int examId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            string role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var exam = await examService.GetExamByIdAsync(examId, userId, role);
            if (exam == null)
                return NotFound($"Exam with ID '{examId}' not found.");

            return Ok(exam);
        }

        [HttpGet("section/{sectionId:int}")]
        public async Task<IActionResult> GetExamsBySectionId(int sectionId, [FromQuery] bool visibleOnly = false)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            string role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var exams = await examService.GetExamsBySectionIdAsync(sectionId, visibleOnly, userId, role);
            return Ok(exams);
        }

        [HttpGet("section/{sectionId:int}/search")]
        public async Task<IActionResult> GetExamByTitle(int sectionId, [FromQuery] string title)
        {
            if (string.IsNullOrWhiteSpace(title))
                return BadRequest("Title query parameter is required.");

            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            string role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var exam = await examService.GetExamByTitleAsync(sectionId, title, userId, role);
            if (exam == null)
                return NotFound($"Exam with title '{title}' not found for section ID '{sectionId}'.");

            return Ok(exam);
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpPost]
        public async Task<IActionResult> CreateExam([FromBody] CreateExamDto examDto)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var createdExam = await examService.CreateExamAsync(examDto, userId, isAdmin);
            return CreatedAtAction(nameof(GetExamById), new { examId = createdExam.Id }, createdExam);
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpPut("{examId:int}")]
        public async Task<IActionResult> UpdateExam(int examId, [FromBody] UpdateExamDto examDto)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var updatedExam = await examService.UpdateExamAsync(examId, examDto, userId, isAdmin);
            if (updatedExam == null)
                return NotFound($"Exam with ID '{examId}' not found.");

            return Ok(updatedExam);
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpPatch("{examId:int}/publish")]
        public async Task<IActionResult> PublishExam(int examId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            bool published = await examService.PublishExamAsync(examId, userId, isAdmin);
            if (!published)
                return NotFound($"Exam with ID '{examId}' not found.");

            return NoContent();
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpPatch("{examId:int}/close")]
        public async Task<IActionResult> CloseExam(int examId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            bool closed = await examService.CloseExamAsync(examId, userId, isAdmin);
            if (!closed)
                return NotFound($"Exam with ID '{examId}' not found.");

            return NoContent();
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpDelete("{examId:int}")]
        public async Task<IActionResult> DeleteExam(int examId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            bool deleted = await examService.DeleteExamAsync(examId, userId, isAdmin);
            if (!deleted)
                return NotFound($"Exam with ID '{examId}' not found.");

            return NoContent();
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
        }
    }
}