using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services
{
    public class ExpiredVisitorCleanupService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ExpiredVisitorCleanupService> _logger;
        private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);

        public ExpiredVisitorCleanupService(
            IServiceScopeFactory scopeFactory,
            ILogger<ExpiredVisitorCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await CleanupExpiredVisitorsAsync(stoppingToken);

            using var timer = new PeriodicTimer(CheckInterval);

            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    await CleanupExpiredVisitorsAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Normal shutdown
            }
        }

        private async Task CleanupExpiredVisitorsAsync(CancellationToken stoppingToken)
        {
            if (stoppingToken.IsCancellationRequested)
                return;

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var visitorService = scope.ServiceProvider.GetRequiredService<IVisitorService>();

                var deletedCount = await visitorService.DeleteExpiredAsync(DateTime.UtcNow);
                if (deletedCount > 0)
                    _logger.LogInformation("Deleted {Count} expired visitor(s).", deletedCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during expired visitor cleanup.");
            }
        }
    }
}