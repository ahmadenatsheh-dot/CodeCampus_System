using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class QuestionController : ControllerBase
    {
        private readonly IQuestionService questionService;

        public QuestionController(IQuestionService questionService)
        {
            this.questionService = questionService;
        }

        [HttpPost]
        public async Task<IActionResult> CreateQuestion([FromBody] CreateQuestionDto dto)
        {
            try
            {
                var created = await questionService.CreateQuestionAsync(dto);
                return Ok(created);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpGet("exam/{examId:int}")]
        public async Task<IActionResult> GetQuestionsByExam(int examId)
        {
            var questions = await questionService.GetQuestionsByExamIdAsync(examId);
            return Ok(questions);
        }

        [HttpGet("exam/{examId:int}/student")]
        public async Task<IActionResult> GetStudentQuestionsByExam(int examId)
        {
            var questions = await questionService.GetStudentQuestionsByExamIdAsync(examId);
            return Ok(questions);
        }

        [HttpDelete("{questionId:int}")]
        public async Task<IActionResult> DeleteQuestion(int questionId)
        {
            bool deleted = await questionService.DeleteQuestionAsync(questionId);
            if (!deleted)
                return NotFound(new { message = $"Question with ID '{questionId}' was not found." });

            return NoContent();
        }
    }
}