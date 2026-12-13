using LutzPath.JobApplicationService.Data;
using LutzPath.JobApplicationService.Discovery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.JobApplicationService.Controllers;

[ApiController]
[Route("api/jobs/discover")]
public class DiscoveryController(JobApplicationsDbContext db, Company[] companies) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search(CancellationToken token, string q = "", int page = 1)
    {
        const int size = 25;
        if (page < 1 || page > int.MaxValue / size) return BadRequest();

        var boards = companies.Select(company => company.BoardToken).ToArray();
        var jobs = db.Listings.AsNoTracking().Where(job => boards.Contains(job.BoardToken));
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            jobs = jobs.Where(j => j.Title.ToLower().Contains(term)
                || j.Company.ToLower().Contains(term)
                || j.Location.ToLower().Contains(term));
        }

        var total = await jobs.CountAsync(token);
        var items = await jobs.OrderBy(j => j.Title).ThenBy(j => j.BoardToken).ThenBy(j => j.Id)
            .Skip((page - 1) * size).Take(size).ToListAsync(token);
        return Ok(new { total, items, hasNext = page * size < total });
    }
}
