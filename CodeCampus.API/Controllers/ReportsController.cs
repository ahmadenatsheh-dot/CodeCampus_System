using CodeCampus.API.Models;
using CodeCampus.API.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using webapi_new;

namespace CodeCampus.API.Controllers;

[ApiController,Authorize(Roles="Instructor,Admin"),Route("api/reports")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class ReportsController(AppDbContext db) : ControllerBase
{
    private int Uid => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private IQueryable<Section> Scope()
    {
        var uid=Uid;
        return User.IsInRole("Admin")?db.Sections:db.Sections.Where(s=>s.InstructorId==uid);
    }

    [HttpGet("sections/{id:int}/roster")]
    public async Task<IActionResult> Roster(int id,CancellationToken ct,int page=1)
    {
        if(!await Scope().AnyAsync(s=>s.Id==id,ct))return NotFound();
        return Ok(await db.Enrollments.Where(e=>e.SectionId==id&&e.IsActive)
            .OrderBy(e=>e.Student!.FullName).ThenBy(e=>e.Id)
            .Select(e=>new{e.Id,studentFullName=e.Student!.FullName,studentEmail=e.Student.Email}).Slice(page,ct));
    }

    [HttpGet("{kind}/{id:int}")]
    public async Task<IActionResult> Results(string kind,int id,CancellationToken ct,int page=1,int? scopeId=null)
    {
        if(kind is not ("exam" or "work" or "section"))return NotFound();
        var scope=Scope();
        int? sectionId=kind switch{
            "exam"=>await db.Exams.Where(e=>e.Id==id).Select(e=>(int?)e.SectionId).SingleOrDefaultAsync(ct),
            "work"=>await db.Assignments.Where(w=>w.Id==id).Select(a=>(int?)a.SectionId).SingleOrDefaultAsync(ct),
            _=>id
        };
        if(kind!="section"&&scopeId.HasValue){
            if(!await db.Targets(kind=="exam").AnyAsync(x=>x.ActivityId==id&&x.SectionId==scopeId,ct))return NotFound();
            sectionId=scopeId;
        }
        var section=await scope.Where(s=>s.Id==sectionId).Select(s=>new{s.Course!.CourseName,s.SectionNumber,
            enrolled=s.Enrollments.Count(e=>e.IsActive)}).SingleOrDefaultAsync(ct);
        if(section==null)return NotFound();
        var exams=db.ExamAttempts.AsNoTracking().Where(a=>((kind=="exam"&&!scopeId.HasValue)||(a.OriginSection??a.Exam!.SectionId)==sectionId) && a.IsSubmitted &&
                kind!="work" && (kind!="exam"||a.ExamId==id))
            .Select(a=>new{a.Id,a.StudentId,a.Student!.FullName,a.Student.Email,Title=a.Exam!.Title,Exam=true,
                Parent=a.ExamId,Score=a.TotalScore,Points=a.Exam.Questions.Sum(q=>q.Marks),Number=a.AttemptNumber,
                a.ViolationCount,a.ManuallyAdjusted});
        var work=db.HomeworkSubmissions.AsNoTracking().Where(h=>((kind=="work"&&!scopeId.HasValue)||(h.OriginSection??h.Assignment.SectionId)==sectionId)&&kind!="exam"&&(kind!="work"||h.AssignmentId==id))
            .Select(h=>new{h.Id,h.StudentId,h.Student.FullName,h.Student.Email,h.Assignment.Title,Exam=false,
                Parent=h.AssignmentId,h.Score,Points=(double)h.Assignment.Points,Number=1,ViolationCount=0,ManuallyAdjusted=false});
        var rows=exams.Concat(work);
        var best=exams.Where(x=>!db.ExamAttempts.Any(a=>a.ExamId==x.Parent&&a.StudentId==x.StudentId&&a.IsSubmitted&&((kind=="exam"&&!scopeId.HasValue)||(a.OriginSection??a.Exam!.SectionId)==sectionId) &&
            ((a.TotalScore??-1)>(x.Score??-1)||((a.TotalScore??-1)==(x.Score??-1)&&a.Id>x.Id))));
        var statistics=await best.Concat(work).Select(x=>new{x.StudentId,x.Score,x.Points,percent=x.Points>0?100*x.Score/x.Points:null})
            .GroupBy(x=>1).Select(g=>new{count=g.Count(),learners=g.Select(x=>x.StudentId).Distinct().Count(),
                mean=g.Average(x=>x.Score),points=g.Max(x=>x.Points),highest=g.Max(x=>x.Score),lowest=g.Min(x=>x.Score),graded=g.Count(x=>x.percent!=null),average=g.Average(x=>x.percent),high=g.Max(x=>x.percent),low=g.Min(x=>x.percent)})
            .FirstOrDefaultAsync(ct);
        var pending=await rows.CountAsync(x=>x.Score==null,ct);
        var data=await rows.OrderBy(x=>x.FullName).ThenBy(x=>x.StudentId).ThenBy(x=>x.Title).ThenBy(x=>x.Exam).ThenBy(x=>x.Id).Slice(page,ct);
        return Ok(new{section,statistics,pending,data});
    }

    [HttpGet("attempts/{id:int}/detail")]
    public async Task<IActionResult> Attempt(int id,CancellationToken ct,int page=1)
    {
        var scope=Scope().Select(s=>s.Id);
        var item=await db.ExamAttempts.Where(a=>a.Id==id&&scope.Contains(a.Exam!.SectionId))
            .Select(a=>new{a.Id,a.ExamId,a.Exam!.Title,a.Student!.StudentNumber,a.Student.FullName,a.Student.Email,a.TotalScore,a.IsSubmitted,a.ManuallyAdjusted,
                a.AttemptNumber,a.SubmittedAt,a.StartedAt,points=a.Exam.Questions.Sum(q=>q.Marks),a.ViolationCount,
                a.ScreenshotViolations,a.CopyPasteViolations,a.TabExitViolations,a.MaxAllowedViolations}).SingleOrDefaultAsync(ct);
        if(item==null)return NotFound();
        var events=await db.ExamEvents.Where(x=>x.AttemptId==id).OrderByDescending(x=>x.Id)
            .Select(x=>new{x.OccurredAt,x.Kind}).Slice(page,ct);
        return Ok(new{item,events});
    }

    [HttpPut("attempts/{id:int}/score")]
    public async Task<IActionResult> Mark(int id,[FromBody] double score,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        await AttemptLock.AcquireAsync(db,id,ct);
        var scope=Scope().Select(s=>s.Id);
        var attempt=await db.ExamAttempts.SingleOrDefaultAsync(a=>a.Id==id&&scope.Contains(a.Exam!.SectionId),ct);
        if(attempt==null)return NotFound();
        var max=await db.Questions.Where(q=>q.ExamId==attempt.ExamId).SumAsync(q=>q.Marks,ct);
        await db.Write("attempt",id,"manual",Uid,attempt.TotalScore,score);
        attempt.AdjustScore(score,max);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    [HttpGet("submissions/{id:int}/detail")]
    public async Task<IActionResult> Submission(int id,CancellationToken ct)
    {
        var scope=Scope().Select(s=>s.Id);
        var record=await db.HomeworkSubmissions.Where(h=>h.Id==id && scope.Contains(h.Assignment.SectionId))
            .Select(h=>new{h.Id,h.AssignmentId,h.Assignment.Title,h.Assignment.Points,h.Student.FullName,h.Student.Email,
                h.SubmittedAt,h.Answer,h.Score,hasFile=h.Attachment!=null}).SingleOrDefaultAsync(ct);
        return record==null?NotFound():Ok(record);
    }

    [HttpGet("assignments/{id:int}/detail")]
    public async Task<IActionResult> Assignment(int id,CancellationToken ct)
    {
        var scope=Scope().Select(s=>s.Id);
        var task=await db.Assignments.Where(a=>a.Id==id&&scope.Contains(a.SectionId))
            .Select(a=>new{a.Id,a.Title,a.DueAt,a.Instructions,a.Expected,a.Points,hasFile=a.Attachment!=null}).SingleOrDefaultAsync(ct);
        return task==null?NotFound():Ok(task);
    }
}
