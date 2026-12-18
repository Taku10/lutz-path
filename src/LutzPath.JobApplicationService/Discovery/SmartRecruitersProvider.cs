using LutzPath.JobApplicationService.Models;

namespace LutzPath.JobApplicationService.Discovery;

// The public postings endpoint is paginated. Never reconcile a partial feed.
public class SmartRecruitersProvider(HttpClient client) : IJobProvider
{
    private record Page(int Offset, int TotalFound, List<Post>? Content);
    private record Post(string? Id, string? Name, Place? Location);
    private record Place(string? FullLocation, string? Country, bool? Remote, bool? Hybrid);

    public async Task<List<Listing>> FetchAsync(Company company, CancellationToken token)
    {
        var board = Uri.EscapeDataString(company.BoardToken);
        var jobs = new List<Listing>();
        var ids = new HashSet<string>();
        int? total = null;
        do
        {
            var page = await client.GetFromJsonAsync<Page>(
                $"https://api.smartrecruiters.com/v1/companies/{board}/postings?limit=100&country=us&offset={jobs.Count}", token);
            if (page?.Content is not { Count: > 0 } || page.Offset != jobs.Count
                || page.TotalFound > 5000 || page.TotalFound < jobs.Count + page.Content.Count
                || (total.HasValue && page.TotalFound != total))
                throw new InvalidDataException("Incomplete or changing SmartRecruiters feed.");
            total = page.TotalFound;
            foreach (var job in page.Content)
            {
                if (string.IsNullOrWhiteSpace(job.Id) || !job.Id.All(char.IsAsciiDigit) || !ids.Add(job.Id)
                    || string.IsNullOrWhiteSpace(job.Name)
                    || !string.Equals(job.Location?.Country, "us", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Unexpected SmartRecruiters posting.");
                jobs.Add(new Listing
                {
                    Id = job.Id, Company = company.Name, BoardToken = company.BoardKey,
                    Title = job.Name.Trim(), Location = job.Location?.FullLocation ?? "United States",
                    Remote = job.Location?.Remote == true && job.Location.Hybrid != true,
                    JobUrl = $"https://jobs.smartrecruiters.com/{board}/{job.Id}"
                });
            }
        } while (jobs.Count < total);
        return jobs;
    }
}
