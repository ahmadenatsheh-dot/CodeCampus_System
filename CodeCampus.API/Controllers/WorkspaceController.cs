using System.Security.Claims;
using CodeCampus.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Controllers;

[Authorize, ApiController, Route("api/workspace")]
public class WorkspaceController(AppDbContext db) : ControllerBase
{
    [Authorize(Roles="Student"),HttpPost("sections/{id:int}/leave")]
    public async Task<IActionResult> Leave(int id){
        var uid=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if(await db.ExamAttempts.AnyAsync(a=>a.StudentId==uid && !a.IsSubmitted && (a.OriginSection??a.Exam!.SectionId)==id))return Conflict();
        var count=await db.Enrollments.Where(e=>e.StudentId==uid && e.SectionId==id && e.IsActive && e.Section!.Semester!.IsActive)
          .ExecuteUpdateAsync(e=>e.SetProperty(x=>x.IsActive,false));
        return count==1?NoContent():NotFound();
    }

    [HttpPut("name")]
    public async Task<IActionResult> Rename([FromBody] NameRequest request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid)) return Unauthorized();
        var name = request.FullName?.Trim();
        if (name == null || name.Length is < 2 or > 100 || name.Any(char.IsControl)) return BadRequest("Invalid name.");
        var user = await db.Users.SingleAsync(u => u.Id == uid);
        user.FullName = name;
        await db.SaveChangesAsync();
        return NoContent();
    }

    public record NameRequest(string FullName);

    [HttpGet("sections")]
    public async Task<IActionResult> Sections()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid)) return Unauthorized();
        var query = db.Sections.AsNoTracking().Where(s => s.Semester!.IsActive);
        var instructor = User.IsInRole("Instructor");
        if (instructor) query = query.Where(s => s.InstructorId == uid);
        else if (User.IsInRole("Student"))
            query = query.Where(s => s.IsActive && s.Enrollments.Any(e => e.StudentId == uid && e.IsActive));
        else if (!User.IsInRole("Admin")) return Forbid();
        return Ok(await query.OrderBy(s => s.Course!.CourseName).ThenBy(s => s.SectionNumber)
            .Select(s => new {
                s.Id, s.SectionNumber, s.MaxCapacity, s.IsActive, s.CourseId,
                s.Course!.CourseName, s.Course.CourseCode, instructorName = s.DisplayName ?? s.Instructor!.FullName, s.DisplayName,
                ownerName = s.Instructor!.FullName, mine = s.InstructorId == uid,
                teachingGroup=(instructor||User.IsInRole("Admin"))?(int?)s.InstructorId:null,
                joinCode = instructor && s.InstructorId == uid ? s.JoinCode : null,
                enrolled = s.Enrollments.Count(e => e.IsActive)
            }).ToListAsync());
    }

    [Authorize(Roles="Admin"),HttpGet("instructors")]
    public async Task<IActionResult> Instructors(int page=1) => Ok(await db.Instructors.AsNoTracking()
        .Where(i => i.IsActive).OrderBy(i => i.FullName).ThenBy(i=>i.Id).Select(i => new {i.Id,i.FullName,i.Email}).Slice(page,default));

    [Authorize(Roles="Admin,Instructor"),HttpGet("attempts/{examId:int}")]
    public async Task<IActionResult> Attempts(int examId)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid)) return Unauthorized();
        bool admin = User.IsInRole("Admin");
        if (!await db.Exams.AnyAsync(e => e.Id == examId && (admin || e.Section!.InstructorId == uid)))
            return NotFound();
        return Ok(await db.ExamAttempts.AsNoTracking().Where(a => a.ExamId == examId && a.IsSubmitted)
            .OrderByDescending(a => a.SubmittedAt).Select(a => new {
                a.Id, a.Student!.FullName, a.Student.Email, a.TotalScore, a.ViolationCount, a.AttemptNumber
            }).ToListAsync());
    }
}
