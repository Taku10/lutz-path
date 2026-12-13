using LutzPath.JobApplicationService.Data;
using LutzPath.JobApplicationService.Discovery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.JobApplicationService.Controllers;

[ApiController]
[Route("api/jobs/dashboard")]
public class DashboardController(JobApplicationsDbContext db, Company[] companies) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken token)
    {
        var boards = companies.Select(c => c.BoardKey).ToArray();
        var open = db.Listings.Where(j => j.ClosedUtc == null && boards.Contains(j.BoardToken));
        var total = await open.Select(j => j.MatchUrl ?? j.JobUrl).Distinct().CountAsync(token);
        var byCompany = await open.GroupBy(j => j.Company)
            .Select(group => new { company = group.Key, count = group.Select(j => j.MatchUrl ?? j.JobUrl).Distinct().Count() })
            .OrderByDescending(item => item.count).ThenBy(item => item.company).ToListAsync(token);
        return Ok(new { total, byCompany });
    }
}
