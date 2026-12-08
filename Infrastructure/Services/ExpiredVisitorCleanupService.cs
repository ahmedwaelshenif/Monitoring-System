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
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var visitorService = scope.ServiceProvider.GetRequiredService<IVisitorService>();

                var now = DateTime.UtcNow;
                var expiredVisitors = await unitOfWork.Repository<Visitor>()
                    .GetAllAsync(v => v.MembershipEndDate <= now);

                if (!expiredVisitors.Any())
                    return;

                _logger.LogInformation("Found {Count} expired visitor(s) to delete.", expiredVisitors.Count());

                foreach (var visitor in expiredVisitors)
                {
                    if (stoppingToken.IsCancellationRequested)
                        break;

                    try
                    {
                        await visitorService.PermanentDeleteAsync(visitor.Id);
                        _logger.LogInformation(
                            "Deleted expired visitor {VisitorId} (MemberId: {MemberId}, ExpiredAt: {EndDate}).",
                            visitor.Id, visitor.MemberId, visitor.MembershipEndDate);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to delete expired visitor {VisitorId}.", visitor.Id);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during expired visitor cleanup.");
            }
        }
    }
}