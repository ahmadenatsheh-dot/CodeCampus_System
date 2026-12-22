using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CodeCampus.API.Services;
using System.Security.Claims;
using webapi_new;

namespace CodeCampus.API.Controllers;
[ApiController,Authorize(Roles="Instructor,Admin"),Route("api/review")]
public sealed class ReviewController(AppDbContext db):ControllerBase
{
    private int Uid=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private IQueryable<int> Sections(){
        var admin=User.IsInRole("Admin");var uid=Uid;
        return db.Sections.Where(s=>admin||s.InstructorId==uid).Select(s=>s.Id);
    }
    private async Task<bool> Allowed(string kind,int id){
        var ids=Sections();
        return kind switch{
            "exam"=>await db.Exams.AnyAsync(e=>e.Id==id&&ids.Contains(e.SectionId)),
            "work"=>await db.Assignments.AnyAsync(h=>h.Id==id&&ids.Contains(h.SectionId)),
            "attempt"=>await db.ExamAttempts.AnyAsync(a=>a.Id==id&&ids.Contains(a.Exam!.SectionId)),
            "submission"=>await db.HomeworkSubmissions.AnyAsync(h=>h.Id==id&&ids.Contains(h.Assignment.SectionId)),
            _=>false
        };
    }
    [HttpPost("{kind}/{id:int}/{operation}")]
    public async Task<IActionResult> Change(string kind,int id,string operation){
        if(kind is not ("exam" or "work")||operation is not ("hide" or "release" or "retire"))return BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        if(kind=="exam")await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Exams WHERE Id={id} FOR UPDATE");
        else await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Assignments WHERE Id={id} FOR UPDATE");
        if(!await Allowed(kind,id))return NotFound();
        if(operation=="retire"){
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT IGNORE INTO RetiredActivity VALUES({kind},{id})");
        }else if(kind=="exam")await db.Exams.Where(e=>e.Id==id).ExecuteUpdateAsync(b=>b.SetProperty(e=>e.HoldGrades,operation=="hide"));
        else await db.Assignments.Where(e=>e.Id==id).ExecuteUpdateAsync(b=>b.SetProperty(e=>e.HoldGrades,operation=="hide"));
        await db.Write(kind,id,operation,Uid);
        await tx.CommitAsync();
        return NoContent();
    }

    public sealed class HistoryRow{
        public long Id{get;set;}
        public DateTime OccurredAt{get;set;}
        public string? ActorName{get;set;}
        public string? Action{get;set;}
        public double? BeforeScore{get;set;}
        public double? AfterScore{get;set;}
        public string? Reason{get;set;}
    }
    private IQueryable<HistoryRow> HistoryOf(string kind,int id)=>db.Database.SqlQuery<HistoryRow>($"""
      SELECT a.Id,a.OccurredAt,u.FullName AS ActorName,a.Action,a.BeforeScore,a.AfterScore,a.Reason
      FROM AcademicTrail a LEFT JOIN Users u ON u.Id=a.Actor WHERE a.Subject={kind} AND a.Target={id}
      """);
    [HttpGet("{kind}/{id:int}/history")]
    public async Task<IActionResult> History(string kind,int id,int page=1){
        if(!await Allowed(kind,id))return NotFound();
        return Ok(await HistoryOf(kind,id).OrderByDescending(x=>x.Id).Slice(page,default));
    }
    public record RestoreRequest(string Reason);
    [HttpPost("{kind}/{id:int}/restore/{entry:long}")]
    public async Task<IActionResult> Restore(string kind,int id,long entry,RestoreRequest dto){
        if(kind is not ("attempt" or "submission")||string.IsNullOrWhiteSpace(dto.Reason)||dto.Reason.Length>500)return BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        if(kind=="attempt")await AttemptLock.AcquireAsync(db,id);
        else await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM HomeworkSubmissions WHERE Id={id} FOR UPDATE");
        if(!await Allowed(kind,id))return NotFound();
        var row=await HistoryOf(kind,id).SingleOrDefaultAsync(x=>x.Id==entry);
        if(row?.BeforeScore is not double score)return BadRequest();
        double? prior;
        if(kind=="attempt"){
            var a=await db.ExamAttempts.SingleAsync(a=>a.Id==id);prior=a.TotalScore;
            a.AdjustScore(score,await db.Questions.Where(q=>q.ExamId==a.ExamId).SumAsync(q=>q.Marks));
        }else{
            var h=await db.HomeworkSubmissions.SingleAsync(a=>a.Id==id);prior=h.Score;h.Score=score;
        }
        await db.Write(kind,id,"restore",Uid,prior,score,dto.Reason);
        await db.SaveChangesAsync();await tx.CommitAsync();return NoContent();
    }
    public sealed class Pulse {public int AttemptId{get;set;}public DateTime LastSeen{get;set;}}
    [HttpGet("live/{id:int}")]
    public async Task<IActionResult> Live(int id,int page=1){
        if(!await Allowed("exam",id))return NotFound();
        var info=await db.Exams.Where(e=>e.Id==id).Select(e=>new{e.Title,e.SectionId,e.Section!.SectionNumber,total=e.Questions.Count}).SingleAsync();
        var attempts=db.ExamAttempts.Where(a=>a.ExamId==id);
        var groups=db.Targets(true).Where(x=>x.ActivityId==id).Select(x=>x.SectionId);
        var eligible=db.Enrollments.Where(e=>groups.Contains(e.SectionId)&&e.IsActive).Select(e=>e.StudentId).Distinct();
        var reached=await eligible.CountAsync(e=>attempts.Any(a=>a.StudentId==e));
        var enrolled=await eligible.CountAsync();
        var stats=await attempts.GroupBy(a=>1).Select(g=>new{
            active=g.Count(a=>!a.IsSubmitted),submitted=g.Count(a=>a.IsSubmitted),started=g.Select(a=>a.StudentId).Distinct().Count(),
            expired=g.Count(a=>a.SubmittedAt==a.ExpiresAt),limit=g.Count(a=>a.IsSubmitted&&a.MaxAllowedViolations!=null&&a.ViolationCount>a.MaxAllowedViolations)
        }).FirstOrDefaultAsync();
        var seen=db.Database.SqlQueryRaw<Pulse>("SELECT AttemptId,LastSeen FROM AttemptContext");
        var rows=await attempts.OrderBy(a=>a.Student!.FullName).ThenByDescending(a=>a.Id).Select(a=>new{
            a.Id,sectionNumber=db.Sections.Where(s=>s.Id==(a.OriginSection??info.SectionId)).Select(s=>s.SectionNumber).First(),a.Student!.FullName,a.Student.StudentNumber,a.StartedAt,a.SubmittedAt,a.ExpiresAt,a.ViolationCount,
            answered=a.StudentAnswers.Count(x=>x.SelectedAnswer!=null&&x.SelectedAnswer!=""),
            last=seen.Where(x=>x.AttemptId==a.Id).Select(x=>(DateTime?)x.LastSeen).FirstOrDefault()??a.StartedAt
        }).Slice(page,default);
        return Ok(new{info,enrolled,waiting=enrolled-reached,stats,rows});
    }
}
