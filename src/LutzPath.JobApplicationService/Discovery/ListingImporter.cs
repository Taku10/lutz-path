using LutzPath.JobApplicationService.Data;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.JobApplicationService.Discovery;

public class ListingImporter(IJobProvider provider, JobApplicationsDbContext db)
{
    public async Task RefreshAsync(Company company, CancellationToken token)
    {
        var listings = await provider.FetchAsync(company, token);
        if (listings.Count == 0) throw new InvalidDataException("Empty employer feed.");

        var previous = await db.Listings.Where(job => job.BoardToken == company.BoardKey)
            .ToDictionaryAsync(job => job.Id, token);

        var now = DateTime.UtcNow;
        foreach (var listing in listings.DistinctBy(job => job.Id))
        {
            ListingDetails.Prepare(listing);
            listing.MissingLastRefresh = false;
            listing.ClosedUtc = null;
            if (previous.Remove(listing.Id, out var existing))
            {
                listing.FirstSeenUtc = existing.FirstSeenUtc;
                db.Entry(existing).CurrentValues.SetValues(listing);
            }
            else
            {
                listing.FirstSeenUtc = now;
                db.Listings.Add(listing);
            }
        }

        // Require two successful, non-empty feeds without this posting before closing it.
        foreach (var missing in previous.Values)
        {
            if (missing.ClosedUtc.HasValue) continue;
            if (missing.MissingLastRefresh) missing.ClosedUtc = now;
            else missing.MissingLastRefresh = true;
        }

        await db.SaveChangesAsync(token);
    }
}
