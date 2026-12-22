﻿using System.Security.Claims;
using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CodeCampus.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService authService;

        public AuthController(IAuthService authService)
        {
            this.authService = authService;
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("register-admin")]
        public async Task<IActionResult> RegisterAdmin([FromBody] RegisterAdminDto dto)
        {
            var result = await authService.RegisterAdminAsync(dto);
            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("register-instructor")]
        public async Task<IActionResult> RegisterInstructor([FromBody] RegisterInstructorDto dto)
        {
            var result = await authService.RegisterInstructorAsync(dto);
            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("admin/create-student")]
        public async Task<IActionResult> CreateStudentByAdmin([FromBody] RegisterStudentDto dto)
        {
            var result = await authService.CreateStudentByAdminAsync(dto);
            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("admin/create-instructor")]
        public async Task<IActionResult> CreateInstructorByAdmin([FromBody] RegisterInstructorDto dto)
        {
            var result = await authService.CreateInstructorByAdminAsync(dto);
            return Ok(result);
        }

        [AllowAnonymous]
        [HttpPost("register-student")]
        public async Task<IActionResult> RegisterStudent([FromBody] RegisterStudentDto dto)
        {
            var result = await authService.RegisterStudentAsync(dto);
            return Ok(result);
        }

        [EnableRateLimiting("AuthVerify2faPolicy")]
        [AllowAnonymous]
        [HttpPost("confirm-email")]
        public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailDto dto)
        {
            var result = await authService.ConfirmEmailAsync(dto);
            return Ok(result);
        }

        [EnableRateLimiting("AuthResendVerificationPolicy")]
        [AllowAnonymous]
        [HttpPost("resend-verification")]
        public async Task<IActionResult> ResendVerification([FromBody] ResendVerificationDto dto)
        {
            var result = await authService.ResendVerificationCodeAsync(dto);
            return Ok(result);
        }

        [EnableRateLimiting("AuthLoginPolicy")]
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var result = await authService.LoginAsync(dto);
            return Ok(result);
        }

        [EnableRateLimiting("AuthVerify2faPolicy")]
        [AllowAnonymous]
        [HttpPost("verify-2fa")]
        public async Task<IActionResult> VerifyTwoFactor([FromBody] VerifyTwoFactorDto dto)
        {
            var result = await authService.VerifyTwoFactorAsync(dto);
            return Ok(result);
        }

        [EnableRateLimiting("AuthForgotPasswordPolicy")]
        [AllowAnonymous]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
        {
            var result = await authService.ForgotPasswordAsync(dto);
            return Ok(result);
        }

        [EnableRateLimiting("AuthResetPasswordPolicy")]
        [AllowAnonymous]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
        {
            var result = await authService.ResetPasswordAsync(dto);
            return Ok(result);
        }

        // تغيير كلمة المرور للمستخدم الحالي (UserId من الـ JWT Token)
        [Authorize]
        [EnableRateLimiting("AuthChangePasswordPolicy")]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            var result = await authService.ChangePasswordAsync(userId, dto);
            return Ok(result);
        }

        [Authorize, HttpGet("session")]
        public IActionResult Session() => NoContent();

        // بيانات المستخدم الحالي المحدّثة مباشرة من قاعدة البيانات
        [Authorize]
        [EnableRateLimiting("AuthMePolicy")]

        [HttpGet("me")]
        public async Task<IActionResult> GetMe()
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            var result = await authService.GetCurrentUserAsync(userId);
            return Ok(result);
        }

        [Authorize(Roles = "Student")]
        [HttpPut("me/student-number")]
        public async Task<IActionResult> SetStudentNumber([FromBody] SetStudentNumberDto dto)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized(new { message = "Invalid user identity in token." });

            var result = await authService.SetStudentNumberAsync(userId, dto);
            return Ok(result);
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
        }
    }
}