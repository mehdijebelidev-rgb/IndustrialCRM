using IndustrialCRM.Application.Services;
using IndustrialCRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IndustrialCRM.Web.BackgroundServices;

public sealed class CompetitorPriceWorker(IServiceScopeFactory scopes, ILogger<CompetitorPriceWorker> log)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
                var ids = await db.CompetitorSources.Where(s => s.Enabled && s.Competitor.Enabled)
                    .Select(s => s.Id).ToListAsync(stoppingToken);
                foreach (var id in ids)
                {
                    await using var run = scopes.CreateAsyncScope();
                    await run.ServiceProvider.GetRequiredService<CompetitorSync>().Run(id, false, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception e) { log.LogError(e, "Competitor sync failed"); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
