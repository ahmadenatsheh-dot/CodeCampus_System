using Microsoft.EntityFrameworkCore;
using webapi_new;
namespace CodeCampus.API.Services;

public static class AcademicTrail
{
    public static Task<int> Write(this AppDbContext db,string subject,int target,string action,int? actor,
        double? before=null,double? after=null,string? reason=null,long? version=null) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO AcademicTrail(Subject,Target,Action,Actor,OccurredAt,BeforeScore,AfterScore,Reason,VersionId)
        VALUES({subject},{target},{action},{actor},UTC_TIMESTAMP(6),{before},{after},{reason},{version})
        """);

    public static IQueryable<int> Retired(this AppDbContext db,string kind) =>
        db.Database.SqlQuery<int>($"SELECT Target AS Value FROM RetiredActivity WHERE Kind={kind}");
}
