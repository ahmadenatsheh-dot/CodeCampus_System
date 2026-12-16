using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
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
            var exams = await examService.GetAllExamsAsync(visibleOnly);
            return Ok(exams);
        }

        [HttpGet("{examId:int}")]
        public async Task<IActionResult> GetExamById(int examId)
        {
            var exam = await examService.GetExamByIdAsync(examId);
            if (exam == null)
                return NotFound($"Exam with ID '{examId}' not found.");

            return Ok(exam);
        }

        [HttpGet("section/{sectionId:int}")]
        public async Task<IActionResult> GetExamsBySectionId(int sectionId, [FromQuery] bool visibleOnly = false)
        {
            var exams = await examService.GetExamsBySectionIdAsync(sectionId, visibleOnly);
            return Ok(exams);
        }

        [HttpGet("section/{sectionId:int}/search")]
        public async Task<IActionResult> GetExamByTitle(int sectionId, [FromQuery] string title)
        {
            if (string.IsNullOrWhiteSpace(title))
                return BadRequest("Title query parameter is required.");

            var exam = await examService.GetExamByTitleAsync(sectionId, title);
            if (exam == null)
                return NotFound($"Exam with title '{title}' not found for section ID '{sectionId}'.");

            return Ok(exam);
        }

        [HttpPost]
        public async Task<IActionResult> CreateExam([FromBody] CreateExamDto examDto)
        {
            try
            {
                var createdExam = await examService.CreateExamAsync(examDto);
                return CreatedAtAction(nameof(GetExamById), new { examId = createdExam.Id }, createdExam);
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

        [HttpPut("{examId:int}")]
        public async Task<IActionResult> UpdateExam(int examId, [FromBody] UpdateExamDto examDto)
        {
            try
            {
                var updatedExam = await examService.UpdateExamAsync(examId, examDto);
                if (updatedExam == null)
                    return NotFound($"Exam with ID '{examId}' not found.");

                return Ok(updatedExam);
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

        [HttpPatch("{examId:int}/publish")]
        public async Task<IActionResult> PublishExam(int examId)
        {
            try
            {
                bool published = await examService.PublishExamAsync(examId);
                if (!published)
                    return NotFound($"Exam with ID '{examId}' not found.");

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [HttpPatch("{examId:int}/close")]
        public async Task<IActionResult> CloseExam(int examId)
        {
            try
            {
                bool closed = await examService.CloseExamAsync(examId);
                if (!closed)
                    return NotFound($"Exam with ID '{examId}' not found.");

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [HttpDelete("{examId:int}")]
        public async Task<IActionResult> DeleteExam(int examId)
        {
            try
            {
                bool deleted = await examService.DeleteExamAsync(examId);
                if (!deleted)
                    return NotFound($"Exam with ID '{examId}' not found.");

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }
    }
}