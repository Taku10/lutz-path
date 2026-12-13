using LutzPath.JobApplicationService.Data;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.JobApplicationService.Discovery;

public class DiscoveryWorker(IServiceScopeFactory scopes, ILogger<DiscoveryWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RefreshAllAsync(stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(error, "Could not refresh employer sources.");
            }
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }

    public async Task RefreshAllAsync(CancellationToken token)
    {
        using var catalog = scopes.CreateScope();
        var db = catalog.ServiceProvider.GetRequiredService<JobApplicationsDbContext>();
        var ids = await db.EmployerSources.Where(s => s.Enabled).Select(s => s.Id).ToListAsync(token);
        foreach (var id in ids)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                using var scope = scopes.CreateScope();
                var sync = scope.ServiceProvider.GetRequiredService<EmployerSync>();
                await sync.RunAsync(id, token, scheduled: true);
            }
            catch (Exception error) when (!token.IsCancellationRequested)
            {
                logger.LogWarning(error, "Could not refresh employer {Id}", id);
            }
        }
    }
}
