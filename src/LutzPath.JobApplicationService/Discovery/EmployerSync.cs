using LutzPath.JobApplicationService.Data;
using LutzPath.JobApplicationService.Models;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.JobApplicationService.Discovery;

public enum SyncResult { Success, Failed, Busy, Disabled }

public class EmployerSync(JobApplicationsDbContext db, ListingImporter importer, ILogger<EmployerSync> logger)
{
    // Manual and hourly imports share this lock in our single API process.
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public async Task<SyncResult> RunAsync(int id, CancellationToken token, bool scheduled = false)
    {
        if (!await Gate.WaitAsync(scheduled ? Timeout.Infinite : 0, token)) return SyncResult.Busy;
        try
        {
            var source = await db.EmployerSources.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id, token);
            if (source == null || !source.Enabled) return SyncResult.Disabled;
            var row = db.EmployerSources.Where(s => s.Id == id);
            try
            {
                await importer.RefreshAsync(source.ToCompany(), token);
            }
            catch (Exception error) when (!token.IsCancellationRequested)
            {
                logger.LogWarning(error, "Keeping previous listings for {Company}", source.Name);
                await row.ExecuteUpdateAsync(update => update.SetProperty(s => s.LastAttemptFailed, true), token);
                return SyncResult.Failed;
            }

            var now = DateTimeOffset.UtcNow;
            await row.ExecuteUpdateAsync(update => update
                .SetProperty(s => s.LastSuccess, now)
                .SetProperty(s => s.LastAttemptFailed, false), token);
            return SyncResult.Success;
        }
        finally
        {
            Gate.Release();
        }
    }
}
