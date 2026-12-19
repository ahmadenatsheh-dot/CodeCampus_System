using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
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
            var section = await sectionService.GetSectionByIdAsync(sectionId);
            if (section == null)
                return NotFound();

            return Ok(section);
        }

        [HttpGet("join/{joinCode}")]
        public async Task<IActionResult> GetSectionByJoinCode(string joinCode)
        {
            var section = await sectionService.GetSectionByJoinCodeAsync(joinCode);
            if (section == null)
                return NotFound();

            return Ok(section);
        }

        [HttpGet("semester/{semesterId:int}")]
        public async Task<IActionResult> GetSectionsBySemesterId(int semesterId, [FromQuery] bool onlyActive = false)
        {
            var sections = await sectionService.GetSectionsBySemesterIdAsync(semesterId, onlyActive);
            return Ok(sections);
        }

        [HttpGet("instructor/{instructorId:int}")]
        public async Task<IActionResult> GetSectionsByInstructorId(int instructorId, [FromQuery] bool onlyActive = false)
        {
            var sections = await sectionService.GetSectionsByInstructorIdAsync(instructorId, onlyActive);
            return Ok(sections);
        }

        [HttpGet("course/{courseId:int}")]
        public async Task<IActionResult> GetSectionsByCourseId(int courseId, [FromQuery] bool onlyActive = false)
        {
            var sections = await sectionService.GetSectionsByCourseIdAsync(courseId, onlyActive);
            return Ok(sections);
        }

        [HttpPost]
        public async Task<IActionResult> CreateSection([FromBody] CreateSectionDto createSectionDto)
        {
            try
            {
                var createdSection = await sectionService.CreateSectionAsync(createSectionDto);
                return CreatedAtAction(nameof(GetSectionById), new { sectionId = createdSection.Id }, createdSection);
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

        [HttpPut("{sectionId:int}")]
        public async Task<IActionResult> UpdateSection(int sectionId, [FromBody] UpdateSectionDto updateSectionDto)
        {
            try
            {
                var updatedSection = await sectionService.UpdateSectionAsync(sectionId, updateSectionDto);
                if (updatedSection == null)
                    return NotFound();

                return Ok(updatedSection);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpDelete("{sectionId:int}")]
        public async Task<IActionResult> DeleteSection(int sectionId)
        {
            try
            {
                var result = await sectionService.DeleteSectionAsync(sectionId);
                if (!result)
                    return NotFound();

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpPatch("{sectionId:int}/activate")]
        public async Task<IActionResult> ActivateSection(int sectionId)
        {
            var result = await sectionService.ActivateSectionAsync(sectionId);
            if (!result)
                return NotFound();

            return NoContent();
        }

        [HttpPatch("{sectionId:int}/deactivate")]
        public async Task<IActionResult> DeactivateSection(int sectionId)
        {
            var result = await sectionService.DeactivateSectionAsync(sectionId);
            if (!result)
                return NotFound();

            return NoContent();
        }
    }
}