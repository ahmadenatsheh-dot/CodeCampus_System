using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StudentAnswerController : ControllerBase
    {
        private readonly IStudentAnswerService answerService;

        public StudentAnswerController(IStudentAnswerService answerService)
        {
            this.answerService = answerService;
        }

        [HttpPost]
        public async Task<IActionResult> SubmitAnswer([FromBody] SubmitAnswerDto dto)
        {
            try
            {
                var result = await answerService.SaveOrUpdateAnswerAsync(dto);
                return Ok(result);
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

        [HttpPatch("{answerId:int}/grade")]
        public async Task<IActionResult> ManualGrade(int answerId, [FromBody] GradeAnswerDto dto)
        {
            try
            {
                var result = await answerService.ManualGradeAsync(answerId, dto);
                if (result == null)
                    return NotFound(new { message = $"Answer with ID '{answerId}' was not found." });

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpGet("attempt/{attemptId:int}")]
        public async Task<IActionResult> GetAnswersByAttempt(int attemptId)
        {
            var answers = await answerService.GetAnswersByAttemptIdAsync(attemptId);
            return Ok(answers);
        }
    }
}