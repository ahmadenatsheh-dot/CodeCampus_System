using System.Security.Claims;
using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CodeCampus.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class SectionController : ControllerBase
    {
        private readonly ISectionService sectionService;

        public SectionController(ISectionService sectionService)
        {
            this.sectionService = sectionService;
        }

        [HttpGet("{sectionId:int}")]
        public async Task<IActionResult> GetSectionById(int sectionId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            string role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var section = await sectionService.GetSectionByIdAsync(sectionId, userId, role);
            if (section == null)
                return NotFound();

            return Ok(section);
        }

        [EnableRateLimiting("JoinSectionPolicy")]
        [HttpGet("join/{joinCode}")]
        public async Task<IActionResult> GetSectionByJoinCode(string joinCode)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            string role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var section = await sectionService.GetSectionByJoinCodeAsync(joinCode, userId, role);
            if (section == null)
                return NotFound();

            return Ok(section);
        }

        [HttpGet("semester/{semesterId:int}")]
        public async Task<IActionResult> GetSectionsBySemesterId(int semesterId, [FromQuery] bool onlyActive = false)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            string role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var sections = await sectionService.GetSectionsBySemesterIdAsync(semesterId, userId, role, onlyActive);
            return Ok(sections);
        }

        // المدرّس يعرض شعبه فقط بدون إرسال أي InstructorId
        [Authorize(Roles = "Instructor")]
        [HttpGet("my")]
        public async Task<IActionResult> GetMySections([FromQuery] bool onlyActive = false)
        {
            if (!TryGetCurrentUserId(out int instructorId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            var sections = await sectionService.GetSectionsByInstructorIdAsync(instructorId, onlyActive, includeJoinCode: true);
            return Ok(sections);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("instructor/{instructorId:int}")]
        public async Task<IActionResult> GetSectionsByInstructorId(int instructorId, [FromQuery] bool onlyActive = false)
        {
            var sections = await sectionService.GetSectionsByInstructorIdAsync(instructorId, onlyActive, includeJoinCode: false);
            return Ok(sections);
        }

        [HttpGet("course/{courseId:int}")]
        public async Task<IActionResult> GetSectionsByCourseId(int courseId, [FromQuery] bool onlyActive = false)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            string role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var sections = await sectionService.GetSectionsByCourseIdAsync(courseId, userId, role, onlyActive);
            return Ok(sections);
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpPost]
        public async Task<IActionResult> CreateSection([FromBody] CreateSectionDto createSectionDto)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var createdSection = await sectionService.CreateSectionAsync(createSectionDto, userId, isAdmin);
            return CreatedAtAction(nameof(GetSectionById), new { sectionId = createdSection.Id }, createdSection);
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpPut("{sectionId:int}")]
        public async Task<IActionResult> UpdateSection(int sectionId, [FromBody] UpdateSectionDto updateSectionDto)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var updatedSection = await sectionService.UpdateSectionAsync(sectionId, updateSectionDto, userId, isAdmin);
            if (updatedSection == null)
                return NotFound();

            return Ok(updatedSection);
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpDelete("{sectionId:int}")]
        public async Task<IActionResult> DeleteSection(int sectionId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var result = await sectionService.DeleteSectionAsync(sectionId, userId, isAdmin);
            if (!result)
                return NotFound();

            return NoContent();
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpPatch("{sectionId:int}/activate")]
        public async Task<IActionResult> ActivateSection(int sectionId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var result = await sectionService.ActivateSectionAsync(sectionId, userId, isAdmin);
            if (!result)
                return NotFound();

            return NoContent();
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpPatch("{sectionId:int}/deactivate")]
        public async Task<IActionResult> DeactivateSection(int sectionId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var result = await sectionService.DeactivateSectionAsync(sectionId, userId, isAdmin);
            if (!result)
                return NotFound();

            return NoContent();
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
        }
    }
}