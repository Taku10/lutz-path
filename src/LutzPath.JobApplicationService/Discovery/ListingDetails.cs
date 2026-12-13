using System.Text.RegularExpressions;
using LutzPath.JobApplicationService.Models;

namespace LutzPath.JobApplicationService.Discovery;

public static class ListingDetails
{
    public static void Prepare(Listing job)
    {
        // Keep meaningful parameters like Stripe's gh_jid. Ignore tracking tags.
        var url = new Uri(job.JobUrl);
        var parameters = url.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(key => !key.StartsWith("utm_", StringComparison.OrdinalIgnoreCase)
                && !key.StartsWith("gh_src=", StringComparison.OrdinalIgnoreCase));
        job.MatchUrl = new UriBuilder(url) { Fragment = "", Query = string.Join("&", parameters) }.Uri.AbsoluteUri;

        var title = job.Title.ToLowerInvariant();
        if (Regex.IsMatch(title, @"\b(intern|internship|co-op)\b"))
            job.Level = "Internship";
        else if (job.Level == null && Regex.IsMatch(title, @"\b(entry[- ]level|new grad(uate)?|early career|junior|jr)\b"))
            job.Level = "Entry-level";

        if (!job.BoardToken.Contains(':'))
            job.Remote = Regex.IsMatch(job.Location, @"\bremote\b", RegexOptions.IgnoreCase)
                && !job.Location.Contains("hybrid", StringComparison.OrdinalIgnoreCase);
    }
}
