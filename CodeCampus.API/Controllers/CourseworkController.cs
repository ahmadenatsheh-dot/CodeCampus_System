using System.Security.Claims;
using CodeCampus.API.Models;
using CodeCampus.API.Enums;
using CodeCampus.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Controllers;

[ApiController, Authorize, Route("api/coursework")]
public class CourseworkController(AppDbContext db,ClusterBridge bridge) : ControllerBase
{
    private const string Staff = "Admin,Instructor";
    private int Uid => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool Student => User.IsInRole("Student");
    private IQueryable<Section> Scope()
    {
        var sections = db.Sections.Where(s => s.Semester!.IsActive);
        if (User.IsInRole("Admin")) return sections;
        var uid = Uid;
        if (User.IsInRole("Instructor")) return sections.Where(s => s.InstructorId == uid);
        return sections.Where(s => s.IsActive && s.Enrollments.Any(e => e.IsActive && e.StudentId == uid));
    }
    private IQueryable<Assignment> InScope()
    {
        var ids = Scope().Select(s => s.Id);
        var linked=db.Targets(false).Where(x=>ids.Contains(x.SectionId)).Select(x=>x.ActivityId);
        var retired=db.Retired("work");var assignments = db.Assignments.Where(a => linked.Contains(a.Id)&&!retired.Contains(a.Id));
        return assignments;
    }

    private IQueryable<Assignment> Visible()
    {
        var assignments = InScope();
        return Student ? assignments.Where(a => a.Status == ExamStatus.Published) : assignments;
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var student = Student;
        if (student) await PublicationWorker.PublishDueAssignmentsAsync(db);
        var uid = Uid;
        var scopes=Scope().Select(s=>s.Id);var targets=(await db.Targets(false).Where(x=>scopes.Contains(x.SectionId)).ToListAsync()).ToLookup(x=>x.ActivityId,x=>x.SectionId);
        var list=await Visible().OrderBy(a => a.DueAt).Select(a => new {
            a.Id, a.Title, a.Instructions, a.SectionId, a.DueAt, a.Points, a.Status, a.PublishAt,
            Expected = student ? null : a.Expected, HasFile = a.Attachment != null, a.HoldGrades, ShortAnswer = a.Expected != null,
            Count = a.Submissions.Count(s => !student || s.StudentId == uid),
            Score = a.Submissions.Where(s => s.StudentId == uid && !a.HoldGrades).Select(s => s.Score).FirstOrDefault()
        }).ToListAsync();
        var published = list.Where(a=>targets.Contains(a.Id)).Select(a=>new{a.Id,a.Title,a.Instructions,a.DueAt,a.Points,a.Expected,a.HasFile,a.HoldGrades,a.ShortAnswer,a.Count,a.Score,
            sectionId=student?targets[a.Id].First():a.SectionId,sectionIds=targets[a.Id],status=(int)a.Status,publishAt=a.PublishAt});
        if (!student) return Ok(published);

        // No instructions, file, answer or submission data in scheduled notices.
        var now = DateTime.UtcNow;
        var scheduled = await InScope().AsNoTracking()
            .Where(a => a.Status == ExamStatus.Draft && a.PublishAt.HasValue && a.PublishAt > now
                && a.DueAt > a.PublishAt && a.Section.IsActive && a.Section.Semester!.IsActive)
            .Select(a => new { a.Id, a.Title, a.PublishAt, a.DueAt }).ToListAsync();
        var rows = published.Select(a => (a.DueAt, Item: (object)a))
            .Concat(scheduled.Where(a => targets.Contains(a.Id)).Select(a =>
                (a.DueAt, Item: (object)new { a.Id, a.Title, a.PublishAt, a.DueAt,
                    sectionId = targets[a.Id].First(), status = (int)ExamStatus.Draft })));
        return Ok(rows.OrderBy(x => x.DueAt).Select(x => x.Item).ToList());
    }

    private static async Task<byte[]?> ReadPdf(IFormFile? file)
    {
        if (file == null) return null;
        if (file.Length is < 5 or > 5242880) return [];
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var bytes = ms.ToArray();
        return bytes.AsSpan().StartsWith("%PDF-"u8)&&bytes.AsSpan(Math.Max(0,bytes.Length-1024)).IndexOf("%%EOF"u8)>=0 ? bytes : [];
    }

    [HttpPost, Authorize(Roles = Staff), RequestSizeLimit(6000000)]
    [HttpPut("{id:int}/draft")]
    public async Task<IActionResult> Create([FromForm] int sectionId, [FromForm] string title,
        [FromForm] string? instructions, [FromForm] DateTimeOffset dueAt, [FromForm] int points,
        [FromForm] bool holdGrades, [FromForm] string? expected, IFormFile? file,
        [FromForm] string? publishMode = null, [FromForm] DateTimeOffset? publishAt = null,
        [FromForm] int[]? additionalSections=null, [FromRoute] int? id=null)
    {
        if (!await Scope().AnyAsync(s => s.Id == sectionId && s.IsActive)) return NotFound();
        var pdf = await ReadPdf(file);
        await using var tx = await db.Database.BeginTransactionAsync();
        Assignment? draft = null;
        if (id.HasValue)
        {
            var key = id.Value;
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Assignments WHERE Id={key} FOR UPDATE");
            draft = await Visible().SingleOrDefaultAsync(a => a.Id == key && a.SectionId == sectionId);
            if (draft == null) return NotFound();
            if (draft.Status != CodeCampus.API.Enums.ExamStatus.Draft) return Conflict();
            if (additionalSections?.Length > 0) return BadRequest();
        }
        // A missing mode on an edit must never publish a draft.
        if (draft == null && publishMode == null) publishMode = "immediate";
        if (pdf?.Length == 0 || string.IsNullOrWhiteSpace(title) || title.Length > 150 ||
            instructions?.Length > 5000 || expected?.Length > 300 || points is < 1 or > 10000 ||
            dueAt <= DateTimeOffset.UtcNow || (pdf == null && draft?.Attachment == null && string.IsNullOrWhiteSpace(instructions)) ||
            publishMode is not ("manual" or "immediate" or "scheduled") ||
            (publishMode == "scheduled" && (!publishAt.HasValue || publishAt.Value <= DateTimeOffset.UtcNow || publishAt.Value >= dueAt)) ||
            (publishMode != "scheduled" && publishAt.HasValue)) return BadRequest();
        if (draft != null)
        {
            draft.Title = title.Trim();
            draft.Instructions = instructions?.Trim() ?? "";
            draft.DueAt = dueAt.UtcDateTime;
            draft.Points = points;
            draft.Expected = string.IsNullOrWhiteSpace(expected) ? null : expected.Trim();
            draft.HoldGrades = holdGrades;
            if (pdf != null) draft.Attachment = await bridge.Pack(pdf, HttpContext.RequestAborted);
            draft.Status = publishMode == "immediate" ? CodeCampus.API.Enums.ExamStatus.Published : CodeCampus.API.Enums.ExamStatus.Draft;
            draft.PublishAt = publishMode == "scheduled" ? publishAt!.Value.UtcDateTime : null;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return NoContent();
        }
        var extra=await db.ValidateTargets(sectionId,additionalSections);
        var entity=new Assignment { SectionId = sectionId, Title = title.Trim(),
            Instructions = instructions?.Trim() ?? "", DueAt = dueAt.UtcDateTime, Points = points,
            HoldGrades = holdGrades, Status = publishMode == "immediate" ? CodeCampus.API.Enums.ExamStatus.Published : CodeCampus.API.Enums.ExamStatus.Draft,
            PublishAt = publishMode == "scheduled" ? publishAt!.Value.UtcDateTime : null,
            Expected = string.IsNullOrWhiteSpace(expected) ? null : expected.Trim(), Attachment = await bridge.Pack(pdf,HttpContext.RequestAborted) };
        db.Assignments.Add(entity);await db.SaveChangesAsync();await db.Link(false,entity.Id,extra);await tx.CommitAsync();
        return NoContent();
    }

    [HttpPost("{id:int}/submit"), Authorize(Roles="Student"), RequestSizeLimit(6000000)]
    public async Task<IActionResult> Submit(int id, [FromForm] string? answer, IFormFile? file)
    {
        var uid = Uid;
        await using var tx=await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Assignments WHERE Id={id} FOR UPDATE");
        var a = await Visible().Where(x => x.Id == id).Select(x => new { x.DueAt, x.Expected, x.Points }).SingleOrDefaultAsync();
        if (a == null) return NotFound();
        var pdf = await ReadPdf(file);
        if (pdf?.Length == 0 || answer?.Length > 8000 ||
            (string.IsNullOrWhiteSpace(answer) && (pdf == null || a.Expected != null))) return BadRequest();
        if (a.DueAt <= DateTime.UtcNow || await db.HomeworkSubmissions.AnyAsync(s => s.AssignmentId == id && s.StudentId == uid))
            return Conflict();
        var sections=db.Targets(false).Where(x=>x.ActivityId==id).Select(x=>x.SectionId);
        var origin=await db.Enrollments.Where(e=>e.StudentId==uid&&e.IsActive&&e.Section!.IsActive&&sections.Contains(e.SectionId)).OrderBy(e=>e.Id).Select(e=>e.SectionId).FirstAsync();
        var submission=new HomeworkSubmission {OriginSection=origin, AssignmentId = id, StudentId = uid,
            SubmittedAt = DateTime.UtcNow, Answer = answer?.Trim() ?? "", Attachment = await bridge.Pack(pdf,HttpContext.RequestAborted),
            Score = a.Expected == null ? null : string.Equals(answer?.Trim(), a.Expected, StringComparison.OrdinalIgnoreCase) ? a.Points : 0 };db.HomeworkSubmissions.Add(submission);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlConnector.MySqlException { Number: 1062 }) { return Conflict(); }
        await db.Write("submission",submission.Id,"submitted",null,null,submission.Score);
        await tx.CommitAsync();
        return NoContent();
    }

    [HttpPut("{id:int}/key"), Authorize(Roles=Staff)]
    public async Task<IActionResult> Correct(int id,[FromBody] string key) =>
        Ok(new { updated=await Services.AnswerKeys.HomeworkAsync(db,id,key,Uid,User.IsInRole("Admin")) });

    [HttpGet("{id:int}/submissions"), Authorize(Roles=Staff)]
    public async Task<IActionResult> Submissions(int id)
    {
        if (!await Visible().AnyAsync(a => a.Id == id)) return NotFound();
        return Ok(await db.HomeworkSubmissions.Where(s => s.AssignmentId == id)
            .Select(s => new { s.Id, s.Student.FullName, s.SubmittedAt, s.Answer, s.Score, HasFile = s.Attachment != null }).ToListAsync());
    }

    [HttpPut("{id:int}/submissions/{sid:int}"), Authorize(Roles=Staff)]
    public async Task<IActionResult> Grade(int id, int sid, [FromBody] double score)
    {
        var uid=Uid; var admin=User.IsInRole("Admin");
        var max = await db.Assignments.Where(a => a.Id == id && (admin||a.Section.InstructorId==uid)).Select(a => (int?)a.Points).SingleOrDefaultAsync();
        if (max == null) return NotFound();
        if (!double.IsFinite(score) || score < 0 || score > max.Value) return BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Assignments WHERE Id={id} FOR UPDATE");
        var item = await db.HomeworkSubmissions.SingleOrDefaultAsync(s => s.Id == sid && s.AssignmentId == id);
        if (item == null) return NotFound();
        await db.Write("submission",sid,"manual",uid,item.Score,score);
        item.Score = score;
        await db.SaveChangesAsync();await tx.CommitAsync();
        return NoContent();
    }

    [HttpGet("{id:int}/file/{sid:int}")]
    public async Task<IActionResult> Download(int id, int sid)
    {
        var ownerId=Uid;
        var files = User.IsInRole("Admin") ? db.Assignments : User.IsInRole("Instructor") ?
            db.Assignments.Where(a=>a.Section.InstructorId==ownerId) : Visible();
        var query = files.Where(a => a.Id == id);
        var uid = Uid;
        bool student = Student;
        var data = sid == 0 ? await query.Select(a => a.Attachment).SingleOrDefaultAsync()
            : await query.SelectMany(a => a.Submissions).Where(s => s.Id == sid && (!student || s.StudentId == uid))
                .Select(s => s.Attachment).SingleOrDefaultAsync();
        data=await bridge.Unpack(data,HttpContext.RequestAborted);
        if (data == null) return NotFound();
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(data, "application/octet-stream", sid == 0 ? "assignment.pdf" : "submission.pdf");
    }

    [HttpPost("{id:int}/release"), Authorize(Roles=Staff)]
    public async Task<IActionResult> Release(int id)
    {
        var item = await Visible().SingleOrDefaultAsync(a => a.Id == id);
        if (item == null) return NotFound();
        item.HoldGrades = false;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("exams/{id:int}/release"), Authorize(Roles=Staff)]
    public async Task<IActionResult> ReleaseExam(int id)
    {
        var ids = Scope().Select(s => s.Id);
        var exam = await db.Exams.SingleOrDefaultAsync(e => e.Id == id && ids.Contains(e.SectionId));
        if (exam == null) return NotFound();
        exam.HoldGrades = false;
        await db.SaveChangesAsync();
        return NoContent();
    }
}
