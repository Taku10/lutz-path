namespace LutzPath.JobApplicationService.Discovery;

public class DiscoveryWorker(IServiceScopeFactory scopes, ILogger<DiscoveryWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await RefreshAllAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }

    public async Task RefreshAllAsync(CancellationToken token)
    {
        using var catalog = scopes.CreateScope();
        var companies = catalog.ServiceProvider.GetRequiredService<Company[]>();
        foreach (var company in companies)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                using var scope = scopes.CreateScope();
                var importer = scope.ServiceProvider.GetRequiredService<ListingImporter>();
                await importer.RefreshAsync(company, token);
            }
            catch (Exception error) when (!token.IsCancellationRequested)
            {
                logger.LogWarning(error, "Keeping previous listings for {Company}", company.Name);
            }
        }
    }
}
