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

        foreach (var listing in listings.DistinctBy(job => job.Id))
        {
            ListingDetails.Prepare(listing);
            if (previous.Remove(listing.Id, out var existing))
                db.Entry(existing).CurrentValues.SetValues(listing);
            else
                db.Listings.Add(listing);
        }

        // Only a successful, non-empty refresh can close missing jobs.
        foreach (var missing in previous.Values)
            missing.ClosedUtc ??= DateTime.UtcNow;

        await db.SaveChangesAsync(token);
    }
}
