using System.ComponentModel.DataAnnotations;
using LutzPath.JobApplicationService.Data;
using LutzPath.JobApplicationService.Discovery;
using LutzPath.JobApplicationService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.JobApplicationService.Controllers;

public record NewEmployer(
    [Required, StringLength(100)] string Name,
    [Required, RegularExpression("Greenhouse|Lever|Ashby|SmartRecruiters")] string Provider,
    [Required, RegularExpression("[a-zA-Z0-9_-]{1,100}")] string BoardToken);

[Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
[ApiController]
[Route("api/jobs/employers")]
public class EmployersController(JobApplicationsDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<List<EmployerSource>> Get(CancellationToken token) =>
        await db.EmployerSources.AsNoTracking().OrderBy(s => s.Name).ToListAsync(token);

    [HttpPost]
    public async Task<IActionResult> Add(NewEmployer request, CancellationToken token)
    {
        if (await db.EmployerSources.AnyAsync(s => s.Provider == request.Provider &&
            s.BoardToken.ToLower() == request.BoardToken.ToLower(), token))
            return Problem(statusCode: 409, detail: "This board is already configured.");

        var source = new EmployerSource
        {
            Name = request.Name.Trim(), Provider = request.Provider, BoardToken = request.BoardToken,
            JobHost = request.Provider switch
            {
                "Lever" => "jobs.lever.co",
                "Ashby" => "jobs.ashbyhq.com",
                "SmartRecruiters" => "jobs.smartrecruiters.com",
                _ => "job-boards.greenhouse.io"
            }
        };
        db.EmployerSources.Add(source);
        await db.SaveChangesAsync(token);
        return Ok(source);
    }

    [HttpPost("{id:int}/sync")]
    public async Task<IActionResult> Sync(int id, [FromServices] EmployerSync sync, CancellationToken token)
    {
        return await sync.RunAsync(id, token) switch
        {
            SyncResult.Success => NoContent(),
            SyncResult.Disabled => Problem(statusCode: 409, detail: "Enable this board before syncing."),
            SyncResult.Busy => Problem(statusCode: 409, detail: "A sync is running. Try again shortly."),
            _ => Problem(statusCode: 422, detail: "No usable listings received. Check the board token. Previous jobs were kept.")
        };
    }

    [HttpPut("{id:int}/enabled")]
    public async Task<IActionResult> SetEnabled(int id, [FromBody] bool enabled, CancellationToken token)
    {
        var source = await db.EmployerSources.FindAsync([id], token);
        if (source == null) return NotFound();
        source.Enabled = enabled;
        await db.SaveChangesAsync(token);
        return NoContent();
    }
}
