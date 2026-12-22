using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services;

internal static class AttemptLock
{
    // All answer writes, grading and submission paths lock the same parent row first.
    internal static Task AcquireAsync(AppDbContext db, int id, CancellationToken ct = default)
        => db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT Id FROM ExamAttempts WHERE Id = {id} FOR UPDATE", ct);
}

public sealed class ExpiredAttemptWorker(IServiceScopeFactory scopes,
    ILogger<ExpiredAttemptWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        do
        {
            try
            {
                while (await ProcessBatchAsync(stoppingToken) == 100)
                    stoppingToken.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to finalize expired attempts. Will retry.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task<int> ProcessBatchAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTime.UtcNow;
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted,ct);
        // MariaDB 10.4 compatibility: SKIP LOCKED is unavailable before MariaDB 10.6.
        // Lock the due rows in a short READ COMMITTED transaction. Concurrent workers
        // serialize on these parent rows; after the first worker commits, the waiting
        // locking read re-evaluates IsSubmitted and will not process rows already finalized.
        var due=await db.ExamAttempts.FromSqlInterpolated($"""
            SELECT * FROM ExamAttempts WHERE IsSubmitted=0 AND ExpiresAt<={now}
            ORDER BY ExpiresAt,Id LIMIT 100 FOR UPDATE
            """).ToListAsync(ct);
        var ids=due.Select(a=>a.Id).ToArray();
        var scores=await db.StudentAnswers.Where(a=>ids.Contains(a.ExamAttemptId))
            .GroupBy(a=>a.ExamAttemptId).Select(g=>new{Id=g.Key,Score=g.Count(a=>a.EarnedMarks==null)>0?(double?)null:g.Sum(a=>a.EarnedMarks??0)})
            .ToDictionaryAsync(x=>x.Id,x=>x.Score,ct);
        foreach(var attempt in due){
            var id=attempt.Id;
            if (attempt is { IsSubmitted: false, IsTimeExpired: true })
            {
                var score=scores.TryGetValue(id,out var value)?value:0;
                attempt.Submit(score??0);if(score==null)attempt.AwaitGrading();
                await db.Write("attempt",id,"expired",null,null,score);
            }
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ids.Length;
    }
}
