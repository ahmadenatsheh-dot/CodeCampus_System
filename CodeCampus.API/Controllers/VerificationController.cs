using System.Security.Claims;
using CodeCampus.API.DTOs;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;


namespace CodeCampus.API.Controllers;

[ApiController, Route("api/Auth"), Authorize]
public class VerificationController(IAuthService auth) : ControllerBase
{
    private int Uid => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [AllowAnonymous, HttpPost("apply-instructor"), EnableRateLimiting("AuthLoginPolicy")]
    public async Task<IActionResult> Apply(RegisterInstructorDto dto) => Ok(await auth.ApplyInstructorAsync(dto));

    [AllowAnonymous, HttpPost("verify-reset"), EnableRateLimiting("AuthResetPasswordPolicy")]
    public async Task<IActionResult> VerifyReset(RecoveryCodeDto dto)
        => Ok(new { ticket = await auth.VerifyRecoveryAsync(dto, null) });

    [HttpPost("request-change"), EnableRateLimiting("AuthChangePasswordPolicy")]
    public async Task<IActionResult> RequestChange()
    {
        await auth.RequestChangeAsync(Uid);
        return NoContent();
    }

    [HttpPost("verify-change"), EnableRateLimiting("AuthChangePasswordPolicy")]
    public async Task<IActionResult> VerifyChange(RecoveryCodeDto dto)
        => Ok(new { ticket = await auth.VerifyRecoveryAsync(dto, Uid) });

    [Authorize(Roles="Student"), HttpPost("link-academic"), EnableRateLimiting("AuthChangePasswordPolicy")]
    public async Task<IActionResult> Link(LinkAcademicDto dto)
    {
        await auth.LinkAcademicAsync(Uid, dto);
        return NoContent();
    }

    [Authorize(Roles="Instructor"), HttpPut("me/employee-number")]
    public async Task<IActionResult> SetEmployee(EmployeeNumberDto dto)
    {
        await auth.SetEmployeeAsync(Uid, dto);
        return NoContent();
    }

}
