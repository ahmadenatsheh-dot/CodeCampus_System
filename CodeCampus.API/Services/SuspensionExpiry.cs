using CodeCampus.API.Models;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services;
public sealed class SuspensionExpiry(IServiceScopeFactory scopes, ILogger<SuspensionExpiry> log) : BackgroundService
{
    internal static void Record(AppDbContext db,User user)
    {
        db.AccountActions.Add(new(){UserId=user.Id,Actor="System",Action="expired",Reason="Temporary suspension expired",OccurredAt=user.SuspendedUntil!.Value});
        user.ExpireSuspension();
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer=new PeriodicTimer(TimeSpan.FromSeconds(30));
        do
        {
            try
            {
                await using var scope=scopes.CreateAsyncScope();
                var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await using var tx=await db.Database.BeginTransactionAsync(ct);
                var now=DateTime.UtcNow;
                var users=await db.Users.FromSqlInterpolated($"SELECT * FROM Users WHERE Suspended=1 AND SuspendedUntil<={now} ORDER BY SuspendedUntil LIMIT 200 FOR UPDATE").ToListAsync(ct);
                foreach(var u in users)Record(db,u);
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            catch(OperationCanceledException)when(ct.IsCancellationRequested){return;}
            catch(Exception ex){log.LogError(ex,"Suspension expiry will retry");}
        }while(await timer.WaitForNextTickAsync(ct));
    }
}
