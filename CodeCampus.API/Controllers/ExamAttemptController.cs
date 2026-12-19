using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExamAttemptController : ControllerBase
    {
        private readonly IExamAttemptService attemptService;

        public ExamAttemptController(IExamAttemptService attemptService)
        {
            this.attemptService = attemptService;
        }

        [HttpPost("start")]
        public async Task<IActionResult> StartAttempt([FromBody] StartExamAttemptDto dto)
        {
            try
            {
                var attempt = await attemptService.StartAttemptAsync(dto);
                return CreatedAtAction(nameof(GetAttempt), new { attemptId = attempt.Id }, attempt);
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

        [HttpPost("{attemptId:int}/violation")]
        public async Task<IActionResult> RecordViolation(int attemptId)
        {
            var attempt = await attemptService.RecordViolationAsync(attemptId);
            if (attempt == null)
                return NotFound(new { message = $"Attempt with ID '{attemptId}' was not found." });

            return Ok(attempt);
        }

        [HttpPost("{attemptId:int}/submit")]
        public async Task<IActionResult> SubmitAttempt(int attemptId)
        {
            try
            {
                var attempt = await attemptService.SubmitAttemptAsync(attemptId);
                if (attempt == null)
                    return NotFound(new { message = $"Attempt with ID '{attemptId}' was not found." });

                return Ok(attempt);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpGet("{attemptId:int}")]
        public async Task<IActionResult> GetAttempt(int attemptId)
        {
            var attempt = await attemptService.GetAttemptByIdAsync(attemptId);
            if (attempt == null)
                return NotFound(new { message = $"Attempt with ID '{attemptId}' was not found." });

            return Ok(attempt);
        }
    }
}