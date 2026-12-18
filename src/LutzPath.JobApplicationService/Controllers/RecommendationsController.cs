using LutzPath.JobApplicationService.Data;
using LutzPath.JobApplicationService.Discovery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.JobApplicationService.Controllers;

[ApiController]
[Route("api/jobs/recommendations")]
public class RecommendationsController(JobApplicationsDbContext db, Company[] companies) : ControllerBase
{
    [HttpPost("{userId:int:min(1)}")]
    public async Task<IActionResult> Recommend(int userId, JobPreferences preferences, CancellationToken token)
    {
        var boards = companies.Select(company => company.BoardKey).ToArray();
        var tracked = from application in db.Applications
                      join job in db.Jobs on application.JobId equals job.Id
                      where application.UserId == userId && job.JobUrl != null
                      select job.JobUrl;

        var savedKeys = (await tracked.ToListAsync(token)).Select(ListingDetails.MatchKey)
            .OfType<string>().Distinct().ToArray();
        var jobs = await db.Listings.AsNoTracking()
            .Where(j => j.ClosedUtc == null && boards.Contains(j.BoardToken) && !savedKeys.Contains(j.MatchUrl ?? j.JobUrl))
            .ToListAsync(token);

        var matcher = new JobMatcher(preferences);
        var matches = jobs.Select(matcher.Score)
            .Where(match => match.Score > 0)
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.Job.Title)
            .ThenBy(match => match.Job.JobUrl)
            .DistinctBy(match => match.Job.MatchUrl ?? match.Job.JobUrl)
            .Take(25).ToList();
        return Ok(matches);
    }
}
