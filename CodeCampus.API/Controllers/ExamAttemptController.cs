using System.Security.Claims;
using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ExamAttemptController : ControllerBase
    {
        private readonly IExamAttemptService attemptService;

        public ExamAttemptController(IExamAttemptService attemptService)
        {
            this.attemptService = attemptService;
        }

        // الطالب يبدأ المحاولة بدون إرسال StudentId (يُقرأ من التوكن)
        [Authorize(Roles = "Student")]
        [HttpPost("start")]
        public async Task<IActionResult> StartAttempt([FromBody] StartExamAttemptDto dto)
        {
            if (!TryGetCurrentUserId(out int studentId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            var attempt = await attemptService.StartAttemptAsync(studentId, dto);
            return CreatedAtAction(nameof(GetAttempt), new { attemptId = attempt.Id }, attempt);
        }

        // الطالب يعرض جميع محاولاته فقط بدون إرسال أي ID
        [Authorize(Roles = "Student")]
        [HttpGet("my")]
        public async Task<IActionResult> GetMyAttempts()
        {
            if (!TryGetCurrentUserId(out int studentId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            var attempts = await attemptService.GetMyAttemptsAsync(studentId);
            return Ok(attempts);
        }

        [Authorize(Roles = "Student")]
        [HttpPost("{attemptId:int}/violation")]
        public async Task<IActionResult> RecordViolation(int attemptId, [FromBody] RecordViolationDto dto)
        {
            if (!TryGetCurrentUserId(out int studentId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            var attempt = await attemptService.RecordViolationAsync(attemptId, studentId, dto.Type);
            if (attempt == null)
                return NotFound(new { message = $"Attempt with ID '{attemptId}' was not found." });

            return Ok(attempt);
        }

        [Authorize(Roles = "Student")]
        [HttpPost("{attemptId:int}/submit")]
        public async Task<IActionResult> SubmitAttempt(int attemptId)
        {
            if (!TryGetCurrentUserId(out int studentId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            var attempt = await attemptService.SubmitAttemptAsync(attemptId, studentId);
            if (attempt == null)
                return NotFound(new { message = $"Attempt with ID '{attemptId}' was not found." });

            return Ok(attempt);
        }

        [HttpGet("{attemptId:int}")]
        public async Task<IActionResult> GetAttempt(int attemptId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            string role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var attempt = await attemptService.GetAttemptByIdAsync(attemptId, userId, role);
            if (attempt == null)
                return NotFound(new { message = $"Attempt with ID '{attemptId}' was not found." });

            return Ok(attempt);
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
        }
    }
}