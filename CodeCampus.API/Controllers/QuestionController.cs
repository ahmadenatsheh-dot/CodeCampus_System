using System.Security.Claims;
using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class QuestionController : ControllerBase
    {
        private readonly IQuestionService questionService;

        public QuestionController(IQuestionService questionService, webapi_new.AppDbContext db)
        {
            this.questionService = questionService;
            this.db = db;
        }

        private readonly webapi_new.AppDbContext db;
        [HttpPost("batch"), Authorize(Roles="Admin,Instructor")]
        public async Task<IActionResult> Batch([FromBody] List<CreateQuestionDto> items)
        {
            if(!TryGetCurrentUserId(out int userId)) return Unauthorized();
            return Ok(await questionService.CreateBatchAsync(items,userId,User.IsInRole("Admin")));
        }

        [HttpPut("{id:int}/key"), Authorize(Roles="Admin,Instructor")]
        public async Task<IActionResult> Correct(int id, [FromBody] string key)
        {
            if(!TryGetCurrentUserId(out int userId)) return Unauthorized();
            return Ok(new {updated=await AnswerKeys.RegradeAsync(db,id,key,userId,User.IsInRole("Admin"))});
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpPost]
        public async Task<IActionResult> CreateQuestion([FromBody] CreateQuestionDto dto)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var created = await questionService.CreateQuestionAsync(dto, userId, isAdmin);
            return Ok(created);
        }

        // للأدمن أو مدرّس الشعبة فقط (يُرجع الإجابات الصحيحة)
        [Authorize(Roles = "Admin,Instructor")]
        [HttpGet("exam/{examId:int}")]
        public async Task<IActionResult> GetQuestionsByExam(int examId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var questions = await questionService.GetQuestionsByExamIdAsync(examId, userId, isAdmin);
            return Ok(questions);
        }

        // للطالب فقط إذا كان مسجلاً ولديه محاولة نشطة بعد بدء الامتحان
        [Authorize(Roles = "Student,Instructor,Admin")]
        [HttpGet("exam/{examId:int}/student")]
        public async Task<IActionResult> GetStudentQuestionsByExam(int examId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            string role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var questions = await questionService.GetStudentQuestionsByExamIdAsync(examId, userId, role);
            return Ok(questions);
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpDelete("{questionId:int}")]
        public async Task<IActionResult> DeleteQuestion(int questionId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            bool deleted = await questionService.DeleteQuestionAsync(questionId, userId, isAdmin);
            if (!deleted)
                return NotFound(new { message = $"Question with ID '{questionId}' was not found." });

            return NoContent();
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
        }
    }
}