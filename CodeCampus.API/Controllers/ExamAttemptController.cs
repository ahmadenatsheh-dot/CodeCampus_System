using Microsoft.EntityFrameworkCore;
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

            var attempt = await attemptService.RecordViolationAsync(attemptId, studentId, dto.Type, dto.EventKey);
            if (attempt == null)
                return NotFound(new { message = $"Attempt with ID '{attemptId}' was not found." });

            return Ok(new { attempt.IsSubmitted });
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

        [Authorize(Roles="Student"),HttpGet("{id:int}/resume")]
        public async Task<IActionResult> Resume(int id,[FromServices] webapi_new.AppDbContext db)
        {
            if(!TryGetCurrentUserId(out int uid))return Unauthorized();
            var e=await db.ExamAttempts.Where(a=>a.Id==id&&a.StudentId==uid&&!a.IsSubmitted&&a.ExpiresAt>DateTime.UtcNow)
              .Select(a=>new {a.Exam!.Id,a.Exam.Title,a.Exam.StartTime,a.Exam.EndTime,a.Exam.SectionId,a.Exam.DurationInMinutes,a.Exam.MaxAttempts}).SingleOrDefaultAsync();
            return e==null?NotFound():Ok(e);
        }
        [Authorize(Roles="Student"),HttpPost("{id:int}/pulse")]
        public async Task<IActionResult> Pulse(int id,[FromServices] webapi_new.AppDbContext db)
        {
            if(!TryGetCurrentUserId(out int uid))return Unauthorized();
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE AttemptContext c JOIN ExamAttempts a ON a.Id=c.AttemptId SET c.LastSeen=UTC_TIMESTAMP(6) WHERE a.Id={id} AND a.StudentId={uid} AND a.IsSubmitted=0 AND a.ExpiresAt>UTC_TIMESTAMP(6)");
            return NoContent();
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
        }
    }
}