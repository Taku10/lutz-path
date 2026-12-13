using LutzPath.JobApplicationService.Data;
using LutzPath.JobApplicationService.Models;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.JobApplicationService.Discovery;

public class EmployerCatalog(JobApplicationsDbContext db)
{
    // Import new configuration entries without undoing dashboard changes on restart.
    public async Task SeedAsync(Company[] companies)
    {
        var sources = await db.EmployerSources.ToListAsync();
        foreach (var company in companies.DistinctBy(c => c.BoardKey))
        {
            if (sources.Any(s => s.ToCompany().BoardKey == company.BoardKey)) continue;
            db.EmployerSources.Add(new EmployerSource
            {
                Name = company.Name, Provider = company.Provider, BoardToken = company.BoardToken,
                JobHost = company.JobHost, Enabled = company.Enabled
            });
        }
        await db.SaveChangesAsync();
    }
}
