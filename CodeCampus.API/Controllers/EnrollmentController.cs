﻿using System.Security.Claims;
using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CodeCampus.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class EnrollmentController : ControllerBase
    {
        private readonly IEnrollmentService enrollmentService;

        public EnrollmentController(IEnrollmentService enrollmentService)
        {
            this.enrollmentService = enrollmentService;
        }

        [HttpGet("{enrollmentId:int}")]
        public async Task<IActionResult> GetEnrollment(int enrollmentId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            string role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var enrollment = await enrollmentService.GetEnrollmentByIdAsync(enrollmentId, userId, role);
            if (enrollment == null)
                return NotFound(new { message = $"Enrollment with ID '{enrollmentId}' was not found." });

            return Ok(enrollment);
        }

        // الطالب يعرض تسجيلاته فقط بدون إرسال أي ID
        [Authorize(Roles = "Student")]
        [HttpGet("my")]
        public async Task<IActionResult> GetMyEnrollments()
        {
            if (!TryGetCurrentUserId(out int studentId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            var enrollments = await enrollmentService.GetEnrollmentsByStudentIdAsync(studentId);
            return Ok(enrollments);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("student/{studentId:int}")]
        public async Task<IActionResult> GetEnrollmentsByStudentId(int studentId)
        {
            var enrollments = await enrollmentService.GetEnrollmentsByStudentIdAsync(studentId);
            return Ok(enrollments);
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpGet("section/{sectionId:int}")]
        public async Task<IActionResult> GetEnrollmentsBySectionId(int sectionId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var enrollments = await enrollmentService.GetEnrollmentsBySectionIdAsync(sectionId, userId, isAdmin);
            return Ok(enrollments);
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpPost]
        public async Task<IActionResult> CreateEnrollment([FromBody] CreateEnrollmentDto createDto)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var enrollment = await enrollmentService.CreateEnrollmentAsync(createDto, userId, isAdmin);
            return CreatedAtAction(nameof(GetEnrollment), new { enrollmentId = enrollment.Id }, enrollment);
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpPost("add-by-email")]
        public async Task<IActionResult> AddStudentsByEmail([FromBody] AddStudentsByEmailDto dto)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var result = await enrollmentService.AddStudentsByEmailAsync(dto, userId, isAdmin);
            return Ok(result);
        }

        // الطالب ينضم للشعبة بكود الانضمام فقط (StudentId من التوكن)
        [Authorize(Roles = "Student")]
        [EnableRateLimiting("JoinSectionPolicy")]
        [HttpPost("join")]
        public async Task<IActionResult> EnrollByJoinCode([FromBody] EnrollByJoinCodeDto enrollDto)
        {
            if (!TryGetCurrentUserId(out int studentId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            var result = await enrollmentService.EnrollByJoinCodeAsync(studentId, enrollDto);
            return CreatedAtAction(nameof(GetEnrollment), new { enrollmentId = result.Id }, result);
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpPatch("{enrollmentId:int}/transfer")]
        public async Task<IActionResult> TransferEnrollment(int enrollmentId, [FromBody] UpdateEnrollmentDto updateEnrollmentDto)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            var updatedEnrollment = await enrollmentService.UpdateEnrollmentAsync(enrollmentId, updateEnrollmentDto, userId, isAdmin);
            if (updatedEnrollment == null)
                return NotFound(new { message = $"Enrollment with ID '{enrollmentId}' was not found." });

            return Ok(updatedEnrollment);
        }

        [Authorize(Roles = "Admin,Instructor")]
        [HttpDelete("{enrollmentId:int}")]
        public async Task<IActionResult> DeleteEnrollment(int enrollmentId)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            bool isAdmin = User.IsInRole("Admin");
            bool deleted = await enrollmentService.DeleteEnrollmentAsync(enrollmentId, userId, isAdmin);
            if (!deleted)
                return NotFound(new { message = $"Enrollment with ID '{enrollmentId}' was not found." });

            return NoContent();
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
        }
    }
}