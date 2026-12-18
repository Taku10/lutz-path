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

public record Recommendation(Listing Job, int Score, List<string> Reasons, List<string> Unmatched);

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
        var unmatched = new List<string>();
        if (skills.Length > 0)
        {
            var skill = skills.FirstOrDefault(s => ContainsTerm(job.Title, s));
            if (skill != null) reasons.Add($"Skill: {skill}");
            else if (job.Description is { } text && skills.FirstOrDefault(s => ContainsTerm(text, s)) is { } mentioned)
                reasons.Add($"Skill in description: {mentioned}");
            else unmatched.Add("Skills");
        }
        if (interests.Length > 0)
        {
            var interest = interests.FirstOrDefault(s => ContainsTerm(job.Title, s));
            if (interest != null) reasons.Add($"Interest: {interest}");
            else unmatched.Add("Interests");
        }
        if (locations.Length > 0)
        {
            var place = locations.FirstOrDefault(s => s.Equals("remote", StringComparison.OrdinalIgnoreCase)
                ? job.Remote : ContainsTerm(job.Location, s));
            if (place != null) reasons.Add($"Location: {place}");
            else unmatched.Add("Location");
        }
        if (!string.IsNullOrWhiteSpace(preferences.PreferredLevel))
        {
            if (job.Level == preferences.PreferredLevel) reasons.Add(job.Level);
            else unmatched.Add("Job level");
        }

        int categories = reasons.Count + unmatched.Count;
        int score = categories == 0 ? 0 : (int)Math.Round(100.0 * reasons.Count / categories);
        return new Recommendation(job, score, reasons, unmatched);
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
