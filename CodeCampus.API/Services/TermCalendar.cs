using CodeCampus.API.Models;
using CodeCampus.API.Roles;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services;
public sealed record TermInput(string Name,string AcademicYear,SemesterType Type,DateTimeOffset Start,DateTimeOffset End);
public sealed class TermRow
{
    public int Id {get;set;}
    public string Name {get;set;}="";
    public string AcademicYear {get;set;}="";
    public string State {get;set;}="";
    public int Type {get;set;}
    public DateTime StartDate {get;set;}
    public DateTime EndDate {get;set;}
}

public static class TermCalendar
{
    public static IQueryable<TermRow> Plans(this AppDbContext db) => db.Database.SqlQueryRaw<TermRow>(
        "SELECT s.Id,p.Name,p.AcademicYear,p.State,s.Type,s.StartDate,s.EndDate FROM Semesters s JOIN TermPlans p ON p.TermId=s.Id");

    public static async Task<Semester?> Transition(AppDbContext db,int? actor=null,int id=0,TermInput? input=null,bool activate=false)
    {
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        await db.Database.ExecuteSqlRawAsync("SELECT Id FROM TermControl WHERE Id=1 FOR UPDATE");
        var now=DateTime.UtcNow;
        if(!await db.Semesters.AnyAsync()){
            db.Semesters.Add(Semester.CreateCurrent());
            await db.SaveChangesAsync();
        }
        await db.Database.ExecuteSqlRawAsync("""
          INSERT INTO TermPlans(TermId,Name,AcademicYear,State)
          SELECT s.Id,CONCAT(YEAR(s.StartDate),' / ',s.Type),CAST(YEAR(s.StartDate) AS CHAR),IF(s.IsActive,'active','archived')
          FROM Semesters s LEFT JOIN TermPlans p ON s.Id=p.TermId WHERE p.TermId IS NULL
          """);
        if(input!=null){
            var start=input.Start.UtcDateTime;
            var end=input.End.UtcDateTime;
            var name=input.Name.Trim();
            var year=input.AcademicYear.Trim();
            if(!Enum.IsDefined(input.Type)||name.Length is <1 or >100||year.Length is <1 or >20||end<=start||start<=now)
                throw new ArgumentException("Select a future start and a later end.");
            if(await db.Plans().AnyAsync(x=>x.Id!=id && x.State=="scheduled" && x.StartDate<end && x.EndDate>start))
                throw new InvalidOperationException("Scheduled semesters overlap.");
            if(id==0){
                var item=Semester.Schedule(input.Type,start,end);
                db.Semesters.Add(item);
                await db.SaveChangesAsync();
                id=item.Id;
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO TermPlans VALUES({id},{name},{year},'scheduled')");
                await db.Write("semester",id,"scheduled",actor);
            }else{
                if(!await db.Plans().AnyAsync(x=>x.Id==id&&x.State=="scheduled"&&x.StartDate>now))throw new InvalidOperationException("Only scheduled semesters can be changed.");
                await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Semesters SET Type={(int)input.Type},StartDate={start},EndDate={end} WHERE Id={id}");
                await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE TermPlans SET Name={name},AcademicYear={year} WHERE TermId={id}");
                await db.Write("semester",id,"rescheduled",actor);
            }
        }
        if(activate){
            if(!await db.Plans().AnyAsync(x=>x.Id==id&&x.State=="scheduled"&&x.EndDate>now))
                throw new InvalidOperationException("Only scheduled semesters can be activated.");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Semesters SET StartDate={now} WHERE Id={id}");
        }
        var pending=await db.Plans().Where(x=>x.State=="scheduled"&&x.StartDate<=now).OrderBy(x=>x.StartDate).ToListAsync();
        var next=pending.LastOrDefault(x=>x.EndDate>now);
        foreach(var old in pending.Where(x=>x!=next)){
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE TermPlans SET State='archived' WHERE TermId={old.Id}");
            await db.Write("semester",old.Id,"archived",actor);
        }
        var active=await db.Semesters.AsNoTracking().SingleOrDefaultAsync(s=>s.IsActive);
        if(active!=null && (active.EndDate<=now||next!=null)){
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Semesters SET IsActive=0,EndDate=LEAST(EndDate,{now}) WHERE Id={active.Id}");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE TermPlans SET State='archived' WHERE TermId={active.Id}");
            await db.Write("semester",active.Id,"archived",actor);
            active=null;
        }
        if(next!=null){
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Semesters SET IsActive=1 WHERE Id={next.Id}");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE TermPlans SET State='active' WHERE TermId={next.Id}");
            await db.Write("semester",next.Id,"activated",actor);
            active=await db.Semesters.AsNoTracking().SingleAsync(s=>s.Id==next.Id);
        }
        await tx.CommitAsync();
        return active;
    }
}
