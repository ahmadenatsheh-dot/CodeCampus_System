using CodeCampus.API.Roles;
using CodeCampus.API.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using webapi_new;

namespace CodeCampus.API.Services;

public static class AnswerKeys
{
    public static string Validate(Question q, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Answer required.");
        var key = value.Trim();
        if (q.QuestionType == QuestionType.TrueFalse)
            return bool.TryParse(key, out var flag) ? (flag ? "true" : "false") : throw new ArgumentException("Invalid answer.");
        if (q.QuestionType == QuestionType.MultipleChoice)
        {
            try
            {
                using var doc = JsonDocument.Parse(q.OptionJson ?? "[]");
                var root = doc.RootElement;
                var choices = root.ValueKind == JsonValueKind.Array ? root.EnumerateArray().Select(x=>x.ToString()).ToList()
                    : root.ValueKind == JsonValueKind.Object ? root.EnumerateObject().Select(p=>p.Value.ToString()).ToList() : [];
                if (choices.Count < 2 || choices.Any(string.IsNullOrWhiteSpace) ||
                    choices.Select(x=>x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=choices.Count ||
                    !choices.Any(x=>x.Trim().Equals(key,StringComparison.OrdinalIgnoreCase)))
                    throw new ArgumentException("Invalid choices or answer.");
            }
            catch (JsonException) { throw new ArgumentException("Invalid choices."); }
        }
        return key;
    }

    public static async Task<int> RegradeAsync(AppDbContext db, int id, string value, int uid, bool admin)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        var examId = await db.Questions.Where(q => q.Id == id && (admin || q.Exam!.Section!.InstructorId == uid))
            .Select(q => (int?)q.ExamId).SingleOrDefaultAsync() ?? throw new KeyNotFoundException("Question not found.");
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Exams WHERE Id = {examId} FOR UPDATE");
        // Use the same attempt locks as submission, manual grades and the expiry worker.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM ExamAttempts WHERE ExamId = {examId} ORDER BY Id FOR UPDATE");
        var q = await db.Questions.SingleAsync(q=>q.Id==id);
        q.CorrectAnswer = Validate(q, value);
        await db.Write("key",id,"key updated",uid);
        var version=await db.Database.SqlQuery<long>($"SELECT LAST_INSERT_ID() AS Value").SingleAsync();
        q.ExactCodeMatch = q.QuestionType == QuestionType.Coding;
        var attempts = await db.ExamAttempts.Where(a => a.ExamId == examId && a.StudentAnswers.Any(x=>x.QuestionId==id))
            .Include(a=>a.StudentAnswers).ToListAsync();
        foreach (var attempt in attempts)
        {
            var answer=attempt.StudentAnswers.Single(a=>a.QuestionId==id);
            var old=answer.EarnedMarks;
            var total=attempt.TotalScore;
            answer.AutoGrade(q);
            await db.Write("answer",answer.Id,"key updated",uid,old,answer.EarnedMarks,version:version);
            if (attempt.IsSubmitted){
                attempt.RecalculateTotalScore(attempt.StudentAnswers);
                await db.Write("attempt",attempt.Id,"regrade",uid,total,attempt.TotalScore,version:version);
            }
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return attempts.Count;
    }

    public static async Task<int> HomeworkAsync(AppDbContext db, int id, string key, int uid, bool admin)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Trim().Length>300) throw new ArgumentException("Invalid answer.");
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Assignments WHERE Id={id} FOR UPDATE");
        var assignment = await db.Assignments.Where(a=>a.Id==id &&
            (admin || a.Section.InstructorId==uid)).SingleOrDefaultAsync() ?? throw new KeyNotFoundException("Assignment not found.");
        assignment.Expected = key.Trim();
        var answers = await db.HomeworkSubmissions.Where(s=>s.AssignmentId==id && s.Answer!="").ToListAsync();
        foreach(var answer in answers){
            var old=answer.Score;
            answer.Score = answer.Answer.Trim().Equals(assignment.Expected,StringComparison.OrdinalIgnoreCase) ? assignment.Points : 0;
            await db.Write("submission",answer.Id,"regrade",uid,old,answer.Score);
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return answers.Count;
    }
}
