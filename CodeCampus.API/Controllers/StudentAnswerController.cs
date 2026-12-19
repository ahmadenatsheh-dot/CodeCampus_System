using System.Security.Claims;
using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class StudentAnswerController : ControllerBase
    {
        private readonly IStudentAnswerService answerService;

        public StudentAnswerController(IStudentAnswerService answerService)
        {
            this.answerService = answerService;
        }

        [Authorize(Roles = "Student")]
        [HttpPost]
        public async Task<IActionResult> SubmitAnswer([FromBody] SubmitAnswerDto dto)
        {
            if (!TryGetCurrentUserId(out int studentId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            var result = await answerService.SaveOrUpdateAnswerAsync(studentId, dto);
            return Ok(result);
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpPatch("{answerId:int}/grade")]
        public async Task<IActionResult> ManualGrade(int answerId, [FromBody] GradeAnswerDto dto)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var result = await answerService.ManualGradeAsync(answerId, dto, userId, isAdmin);
            if (result == null)
                return NotFound(new { message = $"Answer with ID '{answerId}' was not found." });

            return Ok(result);
        }

        [HttpGet("attempt/{attemptId:int}")]
        public async Task<IActionResult> GetAnswersByAttempt(int attemptId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            string role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var answers = await answerService.GetAnswersByAttemptIdAsync(attemptId, userId, role);
            return Ok(answers);
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
        }
    }
}