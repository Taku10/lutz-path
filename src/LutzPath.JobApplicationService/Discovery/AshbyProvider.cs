using LutzPath.JobApplicationService.Models;

namespace LutzPath.JobApplicationService.Discovery;

public record AshbyBoard(List<AshbyJob>? Jobs);
public record AshbyJob(string? Id, string? Title, string? JobUrl, string? Location,
    bool IsListed, string? EmploymentType, string? WorkplaceType, bool? IsRemote, string? DescriptionPlain = null);

public class AshbyProvider(HttpClient client) : IJobProvider
{
    public async Task<List<Listing>> FetchAsync(Company company, CancellationToken token)
    {
        var board = Uri.EscapeDataString(company.BoardToken);
        var feed = await client.GetFromJsonAsync<AshbyBoard>(
            $"https://api.ashbyhq.com/posting-api/job-board/{board}", token);
        return Map(company, feed);
    }

    public static List<Listing> Map(Company company, AshbyBoard? board)
    {
        var results = new List<Listing>();
        foreach (var job in board?.Jobs ?? [])
        {
            if (!job.IsListed || !Guid.TryParse(job.Id, out _) || string.IsNullOrWhiteSpace(job.Title)) continue;
            if (!Uri.TryCreate(job.JobUrl, UriKind.Absolute, out var link)
                || link.Scheme != "https" || link.Host != company.JobHost
                || !link.AbsolutePath.Equals($"/{company.BoardToken}/{job.Id}", StringComparison.OrdinalIgnoreCase)) continue;

            results.Add(new Listing
            {
                Id = job.Id,
                BoardToken = company.BoardKey,
                Company = company.Name,
                Title = job.Title.Trim(),
                Description = job.DescriptionPlain?.Trim(),
                Location = job.Location ?? "",
                JobUrl = link.AbsoluteUri,
                Level = job.EmploymentType == "Intern" ? "Internship" : null,
                Remote = job.WorkplaceType == null ? job.IsRemote == true : job.WorkplaceType == "Remote"
            });
        }
        return results;
    }
}
