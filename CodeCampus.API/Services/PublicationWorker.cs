using CodeCampus.API.Enums;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services;

public sealed class PublicationWorker(IServiceScopeFactory scopes, ILogger<PublicationWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await PublishDueAsync(db, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception ex) { log.LogError(ex, "Scheduled publication will retry."); }
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await PublishDueAssignmentsAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>(), ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception ex) { log.LogError(ex, "Scheduled assignment publication will retry."); }
        } while (await timer.WaitForNextTickAsync(ct));
    }

    public static Task<int> PublishDueAssignmentsAsync(AppDbContext db, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return db.Assignments.Where(a => a.Status == ExamStatus.Draft && a.PublishAt.HasValue && a.PublishAt <= now &&
            a.DueAt > now && a.Section!.IsActive && a.Section.Semester!.IsActive)
            .ExecuteUpdateAsync(u => u.SetProperty(a => a.Status, ExamStatus.Published)
                .SetProperty(a => a.PublishAt, (DateTime?)null), ct);
    }

    public static Task<int> PublishDueAsync(AppDbContext db, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return db.Exams.Where(e => e.Status == ExamStatus.Draft && e.PublishAt.HasValue && e.PublishAt <= now &&
            (e.EndTime == null || e.EndTime > now) && e.Questions.Any() &&
            e.Section!.IsActive && e.Section.Semester!.IsActive)
            .ExecuteUpdateAsync(u => u.SetProperty(e => e.Status, ExamStatus.Published)
                .SetProperty(e => e.PublishAt, (DateTime?)null), ct);
    }
}
