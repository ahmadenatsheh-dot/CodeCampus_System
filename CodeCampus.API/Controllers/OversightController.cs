using System.Security.Claims;
using CodeCampus.API.Models;
using CodeCampus.API.Models_Users;
using CodeCampus.API.Roles;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Controllers;

internal static class Pages
{
    internal static async Task<object> Slice<T>(this IQueryable<T> query,int page,CancellationToken ct,int size=20)
    {
        if (page is < 1 or > 10000000) throw new ArgumentException("Invalid page.");
        var items = await query.Skip((page-1)*size).Take(size+1).ToListAsync(ct);
        var more = items.Count>size;
        if (more) items.RemoveAt(size);
        return new { items,page,more };
    }
}

[ApiController, Authorize(Roles="Admin"), Route("api/oversight")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class OversightController(AppDbContext db) : ControllerBase
{
    private int Uid => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static IQueryable<object> People(IQueryable<User> rows,DateTime now) =>
        rows.Select(u=> new {u.Id,u.FullName,u.Email,role=(int)u.Role,u.CreatedAt,
            number=u is Student ? ((Student)u).StudentNumber : u is Instructor ? ((Instructor)u).EmployeeNumber : null,
            u.IsActive,blocked=u.Suspended && (u.SuspendedUntil==null||u.SuspendedUntil>now),u.SuspendedUntil});

    [HttpGet("users")]
    public async Task<IActionResult> Search(CancellationToken ct,string? q=null,int role=0,string state="all",int after=0)
    {
        var now=DateTime.UtcNow;
        var users=db.Users.AsNoTracking().Where(u=>u.Id>after);
        if(role is <0 or >3 || state is not ("active" or "blocked" or "all"))return BadRequest();
        if(role!=0)users=users.Where(u=>u.Role==(UserRole)role);
        if(state=="active")users=users.Where(u=>u.IsActive && (!u.Suspended || u.SuspendedUntil<=now));
        if(state=="blocked")users=users.Where(u=>u.Suspended && (u.SuspendedUntil==null||u.SuspendedUntil>now));
        var key=q?.Trim();
        if(key?.Length>255)return BadRequest();
        if(!string.IsNullOrEmpty(key))
        {
            // Bound each indexed prefix lookup before merging. Avoid a dependent UNION per user.
            async Task<List<int>> Match(IQueryable<User> candidate) =>
                await candidate.OrderBy(u=>u.Id).Select(u=>u.Id).Take(16).ToListAsync(ct);
            var ids=await Match(users.Where(u=>u.FullName.StartsWith(key)));
            ids.AddRange(await Match(users.Where(u=>u.Email.StartsWith(key))));
            if(role is 0 or 2)
                ids.AddRange(await Match(users.Where(u=>u is Student && ((Student)u).StudentNumber!.StartsWith(key))));
            if(role is 0 or 3)
                ids.AddRange(await Match(users.Where(u=>u is Instructor && ((Instructor)u).EmployeeNumber!.StartsWith(key))));
            var first=ids.Distinct().Order().Take(16).ToArray();
            if (first.Length==0) return Ok(new{items=Array.Empty<object>(),page=1,more=false});
            users=users.Where(u=>first.Contains(u.Id));
        }
        return Ok(await People(users.OrderBy(u=>u.Id),now).Slice(1,ct,15));
    }

    [HttpGet("users/{id:int}")]
    public async Task<IActionResult> Profile(int id,CancellationToken ct)
    {
        var person=await People(db.Users.AsNoTracking().Where(u=>u.Id==id), DateTime.UtcNow).SingleOrDefaultAsync(ct);
        if(person==null)return NotFound();
        var last=await db.AccountActions.Where(x=>x.UserId==id).OrderByDescending(x=>x.Id)
            .Select(x=>new{x.Action,x.Reason,x.Actor,x.OccurredAt}).FirstOrDefaultAsync(ct);
        return Ok(new{person,last});
    }

    [HttpGet("users/{id:int}/{tab}")]
    public async Task<IActionResult> Records(int id,string tab,CancellationToken ct,int page=1)
    {
        var role=await db.Users.Where(u=>u.Id==id).Select(u=>u.Role).SingleOrDefaultAsync(ct);
        if(role==0)return NotFound();
        bool learner=role==UserRole.Student;
        var sections=learner?db.Sections.Where(s=>s.Enrollments.Any(e=>e.StudentId==id)):db.Sections.Where(s=>s.InstructorId==id);
        var ids=sections.Select(s=>s.Id);
        switch(tab)
        {
            case "history":
                return Ok(await db.AccountActions.Where(x=>x.UserId==id).OrderByDescending(x=>x.Id)
                    .Select(x=>new{x.Action,x.Reason,x.Actor,x.OccurredAt,x.Until}).Slice(page,ct));
            case "courses":
                var courses=db.Courses.Where(c=>c.Sections.Any(s=>ids.Contains(s.Id)) ||
                    (!learner && c.InstructorId==id));
                return Ok(await courses.OrderBy(c=>c.CourseName).ThenBy(c=>c.Id)
                    .Select(c=>new{c.CourseName,c.CourseCode,c.IsActive}).Slice(page,ct));
            case "sections":
                return Ok(await sections.OrderByDescending(s=>s.Id)
                    .Select(s=>new{s.Id,s.Course!.CourseName,s.Course.CourseCode,s.SectionNumber,s.IsActive,year=s.Semester!.StartDate,term=s.Semester.Type}).Slice(page,ct));
            case "exams":
                var tests=db.Targets(true).Where(x=>ids.Contains(x.SectionId)).Select(x=>x.ActivityId);
                return Ok(await db.Exams.Where(e=>tests.Contains(e.Id)|| (learner && e.Attempts.Any(a=>a.StudentId==id)))
                    .Where(e=>!learner||e.Status!=Enums.ExamStatus.Draft).OrderByDescending(e=>e.StartTime).ThenBy(e=>e.Id)
                    .Select(e=>new{e.Id,e.Title,e.Status,e.StartTime,e.Section!.SectionNumber,e.Section.Course!.CourseName,
                        score=e.Attempts.Where(a=>a.StudentId==id&&a.IsSubmitted).Max(a=>a.TotalScore)}).Slice(page,ct));
            case "work":
                var tasks=db.Targets(false).Where(x=>ids.Contains(x.SectionId)).Select(x=>x.ActivityId);
                return Ok(await db.Assignments.Where(a=>tasks.Contains(a.Id)||(learner&&a.Submissions.Any(x=>x.StudentId==id)))
                    .OrderByDescending(a=>a.DueAt).ThenBy(a=>a.Id)
                    .Select(a=>new{a.Id,a.Title,a.DueAt,a.Points,a.Section.SectionNumber,a.Section.Course!.CourseName,
                        submission=a.Submissions.Where(s=>s.StudentId==id).Select(s=>new{s.Id,s.Score}).FirstOrDefault()}).Slice(page,ct));
            case "attempts":
            case "events":
                return Ok(await db.ExamAttempts.Where(a=>a.StudentId==id && (tab=="attempts"||a.ViolationCount>0))
                    .OrderByDescending(a=>a.Id).Select(a=>new{a.Id,a.ExamId,a.Exam!.Title,a.TotalScore,a.AttemptNumber,a.StartedAt,
                        a.ViolationCount,a.CopyPasteViolations,a.TabExitViolations,a.ScreenshotViolations}).Slice(page,ct));
            default:return NotFound();
        }
    }

    public record Decision(string Action,string Reason,DateTimeOffset? Until);
    [HttpPost("users/{id:int}/access")]
    public async Task<IActionResult> Access(int id,Decision dto,CancellationToken ct)
    {
        var now=DateTime.UtcNow;
        if (dto.Action is not ("temporary" or "permanent" or "restore") || string.IsNullOrWhiteSpace(dto.Reason) ||
            dto.Reason.Length>500 || (dto.Action=="temporary" && (dto.Until==null||dto.Until.Value.UtcDateTime<=now))) return BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        // Lock administrators in a stable order so concurrent suspensions cannot orphan the site.
        var admins=await db.Users.FromSqlRaw("SELECT * FROM Users WHERE Role=1 ORDER BY Id FOR UPDATE").ToListAsync(ct);
        var actor=admins.SingleOrDefault(a=>a.Id==Uid);
        if(actor==null||actor.IsSuspended||!actor.IsActive)return Forbid();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Users WHERE Id={id} FOR UPDATE",ct);
        var user=await db.Users.SingleOrDefaultAsync(u=>u.Id==id,ct);
        if(user==null)return NotFound();
        bool ban=dto.Action!="restore";
        if(ban==user.IsSuspended)return Conflict(new{message="Status changed. Refresh first."});
        if(ban && user.Role==UserRole.Admin && !admins.Any(u=>u.Id!=id&&u.IsActive&&u.IsEmailConfirmed&&!u.IsSuspended))
            return Conflict(new{message="Last active administrator."});
        var until=dto.Action=="temporary"?dto.Until?.UtcDateTime:null;
        if(user.Suspended&&!user.IsSuspended)SuspensionExpiry.Record(db,user);
        user.SetSuspension(ban,until);
        db.AccountActions.Add(new(){UserId=id,ActorId=Uid,Actor=actor.Email,Action=dto.Action,Reason=dto.Reason.Trim(),OccurredAt=now,Until=until});
        if(ban)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM ExamAttempts WHERE StudentId={id} AND IsSubmitted=0 ORDER BY Id FOR UPDATE",ct);
            var active=await db.ExamAttempts.Include(a=>a.StudentAnswers).Where(a=>a.StudentId==id&&!a.IsSubmitted).ToListAsync(ct);
            foreach(var attempt in active){
                attempt.Submit(attempt.StudentAnswers.Sum(a=>a.EarnedMarks??0));
                if(attempt.StudentAnswers.Any(x=>x.EarnedMarks==null))attempt.AwaitGrading();
                await db.Write("attempt",attempt.Id,"suspended",Uid,null,attempt.TotalScore);
            }
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Ok(new{self=id==Uid});
    }
}
