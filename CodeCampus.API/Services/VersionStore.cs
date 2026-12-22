using CodeCampus.API.DTOs;
using CodeCampus.API.Models;
using CodeCampus.API.QuestionModels;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using webapi_new;
namespace CodeCampus.API.Services;

public static class VersionStore
{
    // Published questions cannot be edited in place. A grading change has a separate history.
    public static async Task Attach(AppDbContext db,Exam exam,ExamAttempt attempt)
    {
        var id=exam.Id;
        var version=await db.Database.SqlQuery<long>($"SELECT Id AS Value FROM ExamVersions WHERE ExamId={id}").SingleOrDefaultAsync();
        if(version==0){
            var questions=await db.Questions.AsNoTracking().Where(q=>q.ExamId==id).OrderBy(q=>q.Id).ToListAsync();
            var content=JsonSerializer.Serialize(new{
                exam.Title,exam.DurationInMinutes,exam.StartTime,exam.EndTime,exam.MaxAttempts,exam.MaxAllowedViolations,exam.HoldGrades,
                points=questions.Sum(q=>q.Marks),
                questions=questions.Select(q=>new StudentQuestionDto{Id=q.Id,ExamId=id,QuestionText=q.QuestionText,
                    QuestionType=q.QuestionType,OptionJson=q.OptionJson,Marks=q.Marks,
                    ProgrammingLanguage=(q as CodingQuestion)?.ProgrammingLanguage,StarterCode=(q as CodingQuestion)?.StarterCode}),
                grading=questions.Select(q=>new{q.Id,q.CorrectAnswer,q.ExactCodeMatch})
            });
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO ExamVersions(ExamId,Body,CreatedAt) VALUES({id},{content},UTC_TIMESTAMP(6)) ON DUPLICATE KEY UPDATE Id=Id");
        }
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO AttemptContext SELECT {attempt.Id},Id,{attempt.OriginSection??exam.SectionId},UTC_TIMESTAMP(6) FROM ExamVersions WHERE ExamId={id}");
    }
    public static async Task<List<StudentQuestionDto>?> Read(AppDbContext db,int id,int student,ClusterBridge? cluster){
        var version=await db.Database.SqlQuery<long>($"""
            SELECT v.Id AS Value FROM ExamVersions v JOIN AttemptContext c ON c.VersionId=v.Id
            JOIN ExamAttempts a ON c.AttemptId=a.Id WHERE a.ExamId={id} AND a.StudentId={student} AND a.IsSubmitted=0
            """).FirstOrDefaultAsync();
        if(version==0)return null;
        var payload=cluster==null?null:await cluster.Cached(version);
        if(payload==null){
            var json=await db.Database.SqlQuery<string>($"SELECT Body AS Value FROM ExamVersions WHERE Id={version}").SingleAsync();
            using var doc=JsonDocument.Parse(json);
            payload=doc.RootElement.GetProperty("questions").GetRawText();
            if(cluster!=null)await cluster.Cache(version,payload);
        }
        return JsonSerializer.Deserialize<List<StudentQuestionDto>>(payload);
    }
}
