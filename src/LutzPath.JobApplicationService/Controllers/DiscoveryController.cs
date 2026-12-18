using LutzPath.JobApplicationService.Data;
using LutzPath.JobApplicationService.Discovery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.JobApplicationService.Controllers;

[ApiController]
[Route("api/jobs/discover")]
public class DiscoveryController(JobApplicationsDbContext db, Company[] companies) : ControllerBase
{
    // Compare with our public catalog only. Never request a submitted URL.
    [HttpGet("lookup")]
    public async Task<IActionResult> Lookup(string url, CancellationToken token)
    {
        if (url.Length > 4096 || ListingDetails.MatchKey(url) is not { } key) return BadRequest();
        var boards = companies.Select(c => c.BoardKey).ToArray();
        var result = await db.Listings.AsNoTracking()
            .Where(j => boards.Contains(j.BoardToken) && (j.MatchUrl == key || (j.MatchUrl == null && j.JobUrl == key)))
            .OrderBy(j => j.ClosedUtc != null).ThenByDescending(j => j.ClosedUtc)
            .ThenBy(j => j.BoardToken).ThenBy(j => j.Id)
            .FirstOrDefaultAsync(token);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet("details")]
    public async Task<IActionResult> Details(string board, string id, CancellationToken token)
    {
        if (!companies.Any(c => c.BoardKey == board)) return NotFound();
        var result = await db.Listings.AsNoTracking()
            .Where(j => j.BoardToken == board && j.Id == id)
            .Select(j => new { j.Description, j.ClosedUtc })
            .SingleOrDefaultAsync(token);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> Search(CancellationToken token, string q = "", int page = 1,
        string? company = null, string? provider = null, string? location = null,
        string? level = null, bool remote = false, bool closed = false, DateTimeOffset? since = null)
    {
        const int size = 25;
        if (page < 1 || page > int.MaxValue / size) return BadRequest();

        var boards = companies.Where(c => provider == null || c.Provider == provider)
            .Select(c => c.BoardKey).ToArray();
        var jobs = db.Listings.AsNoTracking().Where(job => boards.Contains(job.BoardToken));
        var openKeys = jobs.Where(job => job.ClosedUtc == null).Select(job => job.MatchUrl ?? job.JobUrl);
        jobs = closed
            ? jobs.Where(job => job.ClosedUtc != null && !openKeys.Contains(job.MatchUrl ?? job.JobUrl))
            : jobs.Where(job => job.ClosedUtc == null);
        if (since.HasValue) jobs = jobs.Where(job => job.FirstSeenUtc >= since.Value.UtcDateTime);
        if (company != null) jobs = jobs.Where(job => job.Company == company);
        if (level != null) jobs = jobs.Where(job => job.Level == level);
        if (remote) jobs = jobs.Where(job => job.Remote);
        if (!string.IsNullOrWhiteSpace(location))
        {
            var city = location.Trim().ToLowerInvariant();
            jobs = jobs.Where(job => job.Location.ToLower().Contains(city));
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            jobs = jobs.Where(j => j.Title.ToLower().Contains(term)
                || j.Company.ToLower().Contains(term)
                || j.Location.ToLower().Contains(term));
        }

        // Keep each source record, but show one result per posting link.
        var keys = jobs.GroupBy(j => j.MatchUrl ?? j.JobUrl)
            .Select(group => group.Min(j => j.BoardToken + "/" + j.Id));
        var unique = jobs.Where(j => keys.Contains(j.BoardToken + "/" + j.Id));
        var total = await keys.CountAsync(token);
        var items = await unique.OrderBy(j => j.Title).ThenBy(j => j.BoardToken).ThenBy(j => j.Id)
            .Skip((page - 1) * size).Take(size).ToListAsync(token);
        var employers = companies.Select(c => c.Name).Distinct().Order();
        return Ok(new { total, items, employers, hasNext = page * size < total });
    }
}
