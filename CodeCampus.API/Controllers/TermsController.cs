using CodeCampus.API.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using webapi_new;
namespace CodeCampus.API.Controllers;

[Authorize,ApiController,Route("api/terms")]
public sealed class TermsController(AppDbContext db):ControllerBase
{
    private int Uid=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    [HttpGet]
    public async Task<IActionResult> List(){
        var admin=User.IsInRole("Admin");
        return Ok(await db.Plans().Where(p=>admin||p.State=="archived").OrderByDescending(p=>p.StartDate).ToListAsync());
    }
    [HttpPost,Authorize(Roles="Admin")]
    public async Task<IActionResult> Add(TermInput input){await TermCalendar.Transition(db,Uid,0,input);return NoContent();}
    [HttpPut("{id:int}"),Authorize(Roles="Admin")]
    public async Task<IActionResult> Edit(int id,TermInput input){await TermCalendar.Transition(db,Uid,id,input);return NoContent();}
    [HttpPost("{id:int}/activate"),Authorize(Roles="Admin")]
    public async Task<IActionResult> Activate(int id){await TermCalendar.Transition(db,Uid,id,null,true);return NoContent();}
    [HttpGet("{id:int}/archive")]
    public async Task<IActionResult> Archive(int id,string? q=null,int? number=null,int page=1,string? level=null,int? courseId=null,int? sectionId=null)
    {
        if(!await db.Plans().AnyAsync(p=>p.Id==id&&p.State=="archived"))return NotFound();
        int uid=Uid;
        bool student=User.IsInRole("Student");
        var sections=db.Sections.Where(s=>s.SemesterId==id);
        if(student)sections=sections.Where(s=>s.Enrollments.Any(e=>e.StudentId==uid));
        else if(!User.IsInRole("Admin"))sections=sections.Where(s=>s.InstructorId==uid);
        if(!string.IsNullOrWhiteSpace(q))sections=sections.Where(s=>s.Course!.CourseName.Contains(q)||s.Course.CourseCode.StartsWith(q));
        if(number!=null)sections=sections.Where(s=>s.SectionNumber==number);
        if(level=="courses")
        {
            var courses=db.Courses.AsNoTracking().Where(c=>sections.Any(s=>s.CourseId==c.Id))
                .OrderBy(c=>c.CourseName).ThenBy(c=>c.Id)
                .Select(c=>new {c.Id,c.CourseName,c.CourseCode,ownerName=c.Owner==null?null:c.Owner.FullName,
                    count=sections.Count(s=>s.CourseId==c.Id)});
            return Ok(await courses.Slice(page,default));
        }
        if(courseId.HasValue)sections=sections.Where(s=>s.CourseId==courseId.Value);
        if(level=="groups")
        {
            if(!courseId.HasValue)return BadRequest();
            var groups=sections.OrderBy(s=>s.SectionNumber).ThenBy(s=>s.Id)
                .Select(s=>new {s.Id,s.CourseId,s.SectionNumber,instructorName=s.DisplayName??s.Instructor!.FullName});
            return Ok(await groups.Slice(page,default));
        }
        if(level=="content" && (!courseId.HasValue || !sectionId.HasValue))return BadRequest();
        if(sectionId.HasValue)sections=sections.Where(s=>s.Id==sectionId.Value);
        var exams=db.Targets(true);var work=db.Targets(false);
        var records=await sections.OrderBy(s=>s.Course!.CourseName).ThenBy(s=>s.Id)
          .Select(s=>new{s.Id,s.CourseId,s.Course!.CourseName,s.Course.CourseCode,s.SectionNumber,
            exams=db.Exams.Where(e=>exams.Any(x=>x.ActivityId==e.Id&&x.SectionId==s.Id)&&(!student||e.Attempts.Any(a=>a.StudentId==uid&&(a.OriginSection??e.SectionId)==s.Id))).Select(e=>new{e.Id,e.Title,
              score=e.Attempts.Where(a=>student&&a.StudentId==uid&&!e.HoldGrades&&a.IsSubmitted).Max(a=>a.TotalScore)}).ToList(),
            work=db.Assignments.Where(a=>work.Any(x=>x.ActivityId==a.Id&&x.SectionId==s.Id)&&(!student||a.Submissions.Any(h=>h.StudentId==uid&&(h.OriginSection??a.SectionId)==s.Id))).Select(a=>new{a.Id,a.Title,
              submission=a.Submissions.Where(h=>student&&h.StudentId==uid).Select(h=>new{h.Answer,score=a.HoldGrades?null:h.Score,h.SubmittedAt}).FirstOrDefault()}).ToList()
          }).Slice(page,default);
        return Ok(records);
    }
}
