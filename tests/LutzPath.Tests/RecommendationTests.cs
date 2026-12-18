using LutzPath.JobApplicationService.Controllers;
using LutzPath.JobApplicationService.Data;
using LutzPath.JobApplicationService.Discovery;
using LutzPath.JobApplicationService.Models;
using LutzPath.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

public class RecommendationTests
{
    private static Listing Role(string id) => new()
    {
        Id = id, BoardToken = "demo", Company = "Demo", Title = "C# Software Intern",
        Location = "Chicago, IL", Level = "Internship", JobUrl = "https://example.com/" + id
    };

    [Fact]
    public void CountsOnlyFilledCategoriesAndExplainsMatches()
    {
        var matcher = new JobMatcher(new JobPreferences
        {
            Skills = "Python, c#", Interests = "Software, Intern", PreferredLocations = "Denver"
        });
        var result = matcher.Score(Role("1"));
        Assert.Equal(67, result.Score);
        Assert.Equal(new[] { "Skill: c#", "Interest: Software" }, result.Reasons);
    }

    [Fact]
    public void ExplainsDescriptionEvidenceAndUnmatchedPreferences()
    {
        var role = Role("1");
        role.Description = "Use Python and SQL daily.";
        var result = new JobMatcher(new() { Skills = "Java, Python, SQL", PreferredLevel = "Entry-level" }).Score(role);
        Assert.Equal(50, result.Score);
        Assert.Equal("Skill in description: Python", Assert.Single(result.Reasons));
        Assert.Equal("Job level", Assert.Single(result.Unmatched));
    }

    [Fact]
    public void EmptyPreferencesGiveZero()
    {
        Assert.Equal(0, new JobMatcher(new()).Score(Role("1")).Score);
    }

    [Fact]
    public void JavaDoesNotMatchJavaScript()
    {
        var role = Role("1");
        role.Title = "JavaScript Developer";
        Assert.Equal(0, new JobMatcher(new() { Skills = "Java" }).Score(role).Score);
    }

    [Fact]
    public void RemoteAndLevelCanBothMatch()
    {
        var role = Role("1");
        role.Remote = true;
        var matcher = new JobMatcher(new() { PreferredLocations = "Remote", PreferredLevel = "Internship" });
        Assert.Equal(100, matcher.Score(role).Score);
    }

    [Fact]
    public async Task OnlyRecommendsOpenEnabledJobsNotTrackedByThisStudent()
    {
        using var database = new TestDatabase<JobApplicationsDbContext>(options => new(options));
        var db = database.Context;
        var closed = Role("2");
        closed.ClosedUtc = DateTime.UtcNow;
        var disabled = Role("3");
        disabled.BoardToken = "disabled";
        db.Listings.AddRange(Role("1"), closed, disabled, Role("4"));
        db.Jobs.Add(new Job { Id = 1, Company = "Demo", Title = "Intern", JobUrl = Role("1").JobUrl + "?utm_campaign=mail" });
        db.Applications.Add(new JobApplication { UserId = 1, JobId = 1 });
        await db.SaveChangesAsync();
        var controller = new RecommendationsController(db, [new Company("Demo", "demo", "example.com", true)]);
        var preferences = new JobPreferences { PreferredLocations = "Chicago" };
        var first = Assert.IsType<OkObjectResult>(await controller.Recommend(1, preferences, default));
        Assert.Equal("4", Assert.Single(Assert.IsType<List<Recommendation>>(first.Value)).Job.Id);
        var second = Assert.IsType<OkObjectResult>(await controller.Recommend(2, preferences, default));
        Assert.Equal(2, Assert.IsType<List<Recommendation>>(second.Value).Count);
    }
}
