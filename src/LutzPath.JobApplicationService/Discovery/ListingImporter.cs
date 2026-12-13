using LutzPath.JobApplicationService.Data;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.JobApplicationService.Discovery;

public class ListingImporter(IJobProvider provider, JobApplicationsDbContext db)
{
    public async Task RefreshAsync(Company company, CancellationToken token)
    {
        var listings = await provider.FetchAsync(company, token);
        if (listings.Count == 0) throw new InvalidDataException("Empty employer feed.");

        // A failed import rolls back only this employer's changes.
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await db.Listings.Where(job => job.BoardToken == company.BoardToken).ExecuteDeleteAsync(token);
        db.Listings.AddRange(listings);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }
}
