using CodeCampus.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SemesterController : ControllerBase
    {
        private readonly ISemesterService semesterService;
        public SemesterController(ISemesterService semesterService)
        {
            this.semesterService = semesterService;
        }
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] bool activeOnly = false)
        {
            try
            {
                var semesters = await semesterService.GetAllSemestersAsync(activeOnly);
                return Ok(semesters);
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"An error occurred while retrieving semesters: {ex.Message}");
            }
        }
        [HttpGet("{semesterId:int}")]
        public async Task<IActionResult> GetById(int semesterId)
        {
            var semester = await semesterService.GetSemesterByIdAsync(semesterId);
            if (semester == null)
                return NotFound($"Semester with ID '{semesterId}' was not found.");

            return Ok(semester);
        }

        [HttpGet("active")]
        public async Task<IActionResult> GetActive()
        {
            var semester = await semesterService.GetActiveSemesterAsync();
            if (semester == null)
                return NotFound("No active semester found.");

            return Ok(semester);
        }

        [HttpPost("CreateCurrent")]
        public async Task<IActionResult> CreateCurrentSemester()
        {
            try
            {
                var createdSemester = await semesterService.CreateCurrentSemesterAsync();
                return Ok(createdSemester);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [HttpPatch("{semesterId:int}/activate")]
        public async Task<IActionResult> ActivateSemester(int semesterId)
        {
           bool exists = await semesterService.ActivateSemesterAsync(semesterId);
            if (!exists)
                return NotFound($"Semester with ID '{semesterId}' was not found.");
            return Ok($"Semester with ID '{semesterId}' has been activated.");
        }
        [HttpPatch("{semesterId:int}/deactivate")]
        public async Task<IActionResult> DeactivateSemester(int semesterId)
        {
            bool exists = await semesterService.DeactivateSemesterAsync(semesterId);
            if (!exists)
                return NotFound($"Semester with ID '{semesterId}' was not found.");
            return Ok($"Semester with ID '{semesterId}' has been deactivated.");
        }

    }
}
