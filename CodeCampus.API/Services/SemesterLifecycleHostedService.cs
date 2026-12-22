using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CodeCampus.API.Services
{
    public sealed class SemesterLifecycleHostedService : BackgroundService
    {
        private readonly IServiceScopeFactory scopeFactory;
        private readonly ILogger<SemesterLifecycleHostedService> logger;

        public SemesterLifecycleHostedService(
            IServiceScopeFactory scopeFactory,
            ILogger<SemesterLifecycleHostedService> logger)
        {
            this.scopeFactory = scopeFactory;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await SynchronizeAsync(stoppingToken);

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await SynchronizeAsync(stoppingToken);
        }

        private async Task SynchronizeAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<ISemesterService>();
                await service.SynchronizeCurrentSemesterAsync();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Normal application shutdown.
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Automatic semester activation/archive synchronization failed.");
            }
        }
    }
}
