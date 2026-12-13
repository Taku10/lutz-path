using System.ComponentModel.DataAnnotations;
using LutzPath.JobApplicationService.Models;

namespace LutzPath.JobApplicationService.Discovery;

public class JobPreferences
{
    [StringLength(250)] public string? Skills { get; set; }
    [StringLength(250)] public string? Interests { get; set; }
    [StringLength(250)] public string? PreferredLocations { get; set; }
    [RegularExpression("Internship|Entry-level")] public string? PreferredLevel { get; set; }
}

public record Recommendation(Listing Job, int Score, List<string> Reasons);

public class JobMatcher(JobPreferences preferences)
{
    private readonly string[] skills = Split(preferences.Skills);
    private readonly string[] interests = Split(preferences.Interests);
    private readonly string[] locations = Split(preferences.PreferredLocations);

    private static string[] Split(string? value) =>
        (value ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    public Recommendation Score(Listing job)
    {
        var reasons = new List<string>();
        int categories = 0;
        if (skills.Length > 0)
        {
            categories++;
            var skill = skills.FirstOrDefault(s => ContainsTerm(job.Title, s));
            if (skill != null) reasons.Add($"Skill: {skill}");
        }
        if (interests.Length > 0)
        {
            categories++;
            var interest = interests.FirstOrDefault(s => ContainsTerm(job.Title, s));
            if (interest != null) reasons.Add($"Interest: {interest}");
        }
        if (locations.Length > 0)
        {
            categories++;
            var place = locations.FirstOrDefault(s => s.Equals("remote", StringComparison.OrdinalIgnoreCase)
                ? job.Remote : ContainsTerm(job.Location, s));
            if (place != null) reasons.Add($"Location: {place}");
        }
        if (!string.IsNullOrWhiteSpace(preferences.PreferredLevel))
        {
            categories++;
            if (job.Level == preferences.PreferredLevel) reasons.Add(job.Level);
        }

        int score = categories == 0 ? 0 : (int)Math.Round(100.0 * reasons.Count / categories);
        return new Recommendation(job, score, reasons);
    }

    // Match Java without counting JavaScript. Keep punctuation in skills such as C#.
    private static bool ContainsTerm(string text, string term)
    {
        int start = text.IndexOf(term, StringComparison.OrdinalIgnoreCase);
        while (start >= 0)
        {
            int end = start + term.Length;
            if ((start == 0 || !char.IsLetterOrDigit(text[start - 1])) &&
                (end == text.Length || !char.IsLetterOrDigit(text[end]))) return true;
            start = text.IndexOf(term, start + 1, StringComparison.OrdinalIgnoreCase);
        }
        return false;
    }
}
