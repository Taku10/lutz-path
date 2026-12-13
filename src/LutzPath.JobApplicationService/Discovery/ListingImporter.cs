using LutzPath.JobApplicationService.Data;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.JobApplicationService.Discovery;

public class ListingImporter(IJobProvider provider, JobApplicationsDbContext db)
{
    public async Task RefreshAsync(CancellationToken token)
    {
        var listings = await provider.FetchAsync(token);
        if (listings.Count == 0) throw new InvalidDataException("Empty employer feed.");

        // Replace only the public catalog. Roll back if any insert fails.
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await db.Listings.ExecuteDeleteAsync(token);
        db.Listings.AddRange(listings);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }
}
