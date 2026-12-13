using LutzPath.JobApplicationService.Models;

namespace LutzPath.JobApplicationService.Discovery;

public record LeverCategories(string? Location, string? Commitment = null);
public record LeverPosting(string? Id, string? Text, string? HostedUrl, LeverCategories? Categories,
    string? WorkplaceType = null);

public class LeverProvider(HttpClient client) : IJobProvider
{
    public async Task<List<Listing>> FetchAsync(Company company, CancellationToken token)
    {
        var board = Uri.EscapeDataString(company.BoardToken);
        var jobs = await client.GetFromJsonAsync<List<LeverPosting>>(
            $"https://api.lever.co/v0/postings/{board}?mode=json", token);
        return Map(company, jobs);
    }

    public static List<Listing> Map(Company company, List<LeverPosting>? jobs)
    {
        var results = new List<Listing>();
        if (jobs == null) return results;

        foreach (var job in jobs.DistinctBy(j => j.Id))
        {
            if (!Guid.TryParseExact(job.Id, "D", out _) || string.IsNullOrWhiteSpace(job.Text)) continue;
            if (!Uri.TryCreate(job.HostedUrl, UriKind.Absolute, out var link)
                || link.Scheme != "https" || !link.Host.Equals(company.JobHost, StringComparison.OrdinalIgnoreCase)
                || !link.AbsolutePath.StartsWith($"/{company.BoardToken}/", StringComparison.OrdinalIgnoreCase)) continue;

            results.Add(new Listing
            {
                Id = job.Id,
                BoardToken = company.BoardKey,
                Company = company.Name,
                Remote = job.WorkplaceType == "remote",
                Level = job.Categories?.Commitment == "Internship" ? "Internship" : null,
                Title = job.Text.Trim(),
                Location = job.Categories?.Location ?? "",
                JobUrl = link.AbsoluteUri
            });
        }
        return results;
    }
}
