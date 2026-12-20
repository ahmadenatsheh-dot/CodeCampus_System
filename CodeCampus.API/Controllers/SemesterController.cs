﻿﻿using CodeCampus.API.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace CodeCampus.API.Controllers
{
    [Authorize]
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
            // Students only see the automatically active semester; archived semesters remain
            // stored for historical records and are available to staff/admin.
            if (User.IsInRole("Student"))
                activeOnly = true;

            var semesters = await semesterService.GetAllSemestersAsync(activeOnly);
            return Ok(semesters);
        }

        [HttpGet("{semesterId:int}")]
        public async Task<IActionResult> GetById(int semesterId)
        {
            var semester = await semesterService.GetSemesterByIdAsync(semesterId);
            if (semester == null || (User.IsInRole("Student") && !semester.IsActive))
                return NotFound();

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

    }
}