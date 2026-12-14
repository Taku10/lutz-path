using LutzPath.JobApplicationService.Models;
using System.Text.Json.Serialization;

namespace LutzPath.JobApplicationService.Discovery;

public record Company(string Name, string BoardToken, string JobHost, bool Enabled, string Provider = "Greenhouse")
{
    // Keep existing Greenhouse keys and distinguish Lever boards with the same name.
    public string BoardKey => Provider == "Greenhouse" ? BoardToken : $"{Provider}:{BoardToken}";
}

public interface IJobProvider
{
    Task<List<Listing>> FetchAsync(Company company, CancellationToken token);
}

public record Board(List<Posting> Jobs);
public record Place(string? Name);
public record Posting(long Id, string? Title, Place? Location,
    [property: JsonPropertyName("absolute_url")] string? Url, string? Content = null);

public class GreenhouseProvider(HttpClient client) : IJobProvider
{
    public async Task<List<Listing>> FetchAsync(Company company, CancellationToken token)
    {
        var board = await client.GetFromJsonAsync<Board>(
            $"https://boards-api.greenhouse.io/v1/boards/{Uri.EscapeDataString(company.BoardToken)}/jobs?content=true", token);
        return Map(company, board);
    }

    public static List<Listing> Map(Company company, Board? board)
    {
        var results = new List<Listing>();
        if (board?.Jobs == null) return results;

        foreach (var job in board.Jobs.DistinctBy(j => j.Id))
        {
            if (job.Id <= 0 || string.IsNullOrWhiteSpace(job.Title)) continue;
            if (!Uri.TryCreate(job.Url, UriKind.Absolute, out var link)
                || link.Scheme != "https" || !link.Host.Equals(company.JobHost, StringComparison.OrdinalIgnoreCase)) continue;

            results.Add(new Listing
            {
                Id = job.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Company = company.Name,
                BoardToken = company.BoardKey,
                Title = job.Title.Trim(),
                Description = PostingText.FromHtml(job.Content),
                Location = job.Location?.Name ?? "",
                JobUrl = link.AbsoluteUri
            });
        }
        return results;
    }
}

// Wrap any provider to add logging without changing how it fetches jobs.
public class LoggingProvider(IJobProvider inner, ILogger<LoggingProvider> logger) : IJobProvider
{
    public async Task<List<Listing>> FetchAsync(Company company, CancellationToken token)
    {
        var listings = await inner.FetchAsync(company, token);
        logger.LogInformation("Received {Count} valid listings from {Company}", listings.Count, company.Name);
        return listings;
    }
}
