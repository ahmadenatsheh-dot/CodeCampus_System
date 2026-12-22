using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services;
public sealed class AudienceRow
{
    public int ActivityId {get;set;}
    public int SectionId {get;set;}
}
public static class Audience
{
    public static IQueryable<AudienceRow> Targets(this AppDbContext db,bool exam) =>
        db.Database.SqlQueryRaw<AudienceRow>(exam?
        "SELECT Id AS ActivityId,SectionId FROM Exams UNION ALL SELECT ActivityId,SectionId FROM ExamSections":
        "SELECT Id AS ActivityId,SectionId FROM Assignments UNION ALL SELECT ActivityId,SectionId FROM AssignmentSections");

    public static async Task<int[]> ValidateTargets(this AppDbContext db,int main,int[]? additional)
    {
        var ids=(additional??[]).Distinct().Where(x=>x!=main).ToArray();
        if(ids.Length==0)return ids;
        var head=await db.Sections.SingleAsync(s=>s.Id==main);
        // A single instructor controls grading for all sections of this assessment.
        var count=await db.Sections.CountAsync(s=>ids.Contains(s.Id)&&s.IsActive&&s.CourseId==head.CourseId&&
            s.InstructorId==head.InstructorId&&s.SemesterId==head.SemesterId&&s.Semester!.IsActive);
        if(count!=ids.Length)throw new ArgumentException("Choose active sections of the same course and instructor.");
        return ids;
    }
    public static async Task Link(this AppDbContext db,bool exam,int activity,int[] ids){
        foreach(var section in ids){
            if(exam)await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO ExamSections VALUES({activity},{section})");
            else await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO AssignmentSections VALUES({activity},{section})");
        }
    }
}
