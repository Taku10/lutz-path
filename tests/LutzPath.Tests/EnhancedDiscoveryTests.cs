using LutzPath.JobApplicationService.Controllers;
using LutzPath.JobApplicationService.Data;
using LutzPath.JobApplicationService.Discovery;
using LutzPath.JobApplicationService.Models;
using LutzPath.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

public class EnhancedDiscoveryTests
{
    private readonly Company company = new("Notion", "notion", "jobs.ashbyhq.com", true, "Ashby");
    private const string Id = "939da8ac-3f55-4e23-8b13-ed4867a8f4e0";
    private readonly AshbyJob job = new(Id, "Engineer", "https://jobs.ashbyhq.com/notion/" + Id,
        "Chicago", true, "FullTime", "Hybrid", true);

    [Fact]
    public void GreenhouseConvertsEncodedParagraphsAndLists()
    {
        var text = PostingText.FromHtml("&lt;p&gt;Design &amp;amp; build&lt;/p&gt;<ul><li>Write tests</li></ul>");
        Assert.Equal("Design & build\n\n• Write tests", text);
    }

    [Fact]
    public async Task DescriptionsAreOnlyReturnedByEnabledBoardDetails()
    {
        using var database = new TestDatabase<JobApplicationsDbContext>(options => new(options));
        var board = new AshbyBoard([job with { DescriptionPlain = "Example description" }]);
        var listing = Assert.Single(AshbyProvider.Map(company, board));
        database.Context.Listings.Add(listing);
        await database.Context.SaveChangesAsync();
        Assert.DoesNotContain("Example description", JsonSerializer.Serialize(listing));
        var controller = new DiscoveryController(database.Context, [company]);
        var result = await controller.Details(company.BoardKey, Id, default);
        Assert.Contains("Example description", JsonSerializer.Serialize(Assert.IsType<OkObjectResult>(result).Value));
        var disabled = new DiscoveryController(database.Context, []);
        Assert.IsType<NotFoundResult>(await disabled.Details(company.BoardKey, Id, default));
    }

    [Fact]
    public void MissingRemoteFlagDoesNotBreakAnAshbyBoard()
    {
        var json = """
            {"jobs":[{"id":"939da8ac-3f55-4e23-8b13-ed4867a8f4e0","title":"Intern","isListed":true,
            "jobUrl":"https://jobs.ashbyhq.com/notion/939da8ac-3f55-4e23-8b13-ed4867a8f4e0","isRemote":null}]}
            """;
        var board = JsonSerializer.Deserialize<AshbyBoard>(json, JsonSerializerOptions.Web);
        Assert.False(Assert.Single(AshbyProvider.Map(company, board)).Remote);
    }

    [Fact]
    public void MapsPublicJobsAndRespectsHybridWorkplace()
    {
        var board = new AshbyBoard([job, job with { IsListed = false }, job with { JobUrl = "https://example.org" }]);
        var listing = Assert.Single(AshbyProvider.Map(company, board));
        Assert.False(listing.Remote);
        Assert.Equal("Chicago", listing.Location);
    }

    [Theory]
    [InlineData("Software Engineer Intern", "Internship")]
    [InlineData("Junior Developer", "Entry-level")]
    [InlineData("New Grad Engineer", "Entry-level")]
    [InlineData("Internal Tools Engineer", null)]
    public void ClassifiesTitles(string title, string? level)
    {
        var listing = AshbyProvider.Map(company, new AshbyBoard([job with { Title = title }])).Single();
        ListingDetails.Prepare(listing);
        Assert.Equal(level, listing.Level);
    }

    private class Feed : IJobProvider
    {
        public List<Listing> Jobs { get; set; } = [];
        public Task<List<Listing>> FetchAsync(Company company, CancellationToken token) => Task.FromResult(Jobs);
    }

    private Listing Make(string id, string url) => new()
    {
        Id = id, Company = company.Name, BoardToken = company.BoardKey, JobUrl = url,
        Location = "Chicago", Title = "Junior Developer", Remote = true
    };

    [Fact]
    public async Task TwoSuccessfulOmissionsCloseAndReturningJobsResetTheGracePeriod()
    {
        using var database = new TestDatabase<JobApplicationsDbContext>(options => new(options));
        var feed = new Feed();
        var importer = new ListingImporter(feed, database.Context);
        feed.Jobs = [Make("1", "https://example.com/1")];
        await importer.RefreshAsync(company, default);
        feed.Jobs = [Make("2", "https://example.com/2")];
        await importer.RefreshAsync(company, default);
        var db = database.Context;
        db.ChangeTracker.Clear();
        Assert.Null(db.Listings.Single(j => j.Id == "1").ClosedUtc);
        feed.Jobs = [Make("1", "https://example.com/1")];
        await importer.RefreshAsync(company, default);
        Assert.False(db.Listings.Single(j => j.Id == "1").MissingLastRefresh);
        feed.Jobs = [Make("2", "https://example.com/2")];
        await importer.RefreshAsync(company, default);
        feed.Jobs = [];
        await Assert.ThrowsAsync<InvalidDataException>(() => importer.RefreshAsync(company, default));
        db.ChangeTracker.Clear();
        Assert.Null(db.Listings.Single(j => j.Id == "1").ClosedUtc);
        feed.Jobs = [Make("2", "https://example.com/2")];
        await importer.RefreshAsync(company, default);
        Assert.NotNull(db.Listings.Single(j => j.Id == "1").ClosedUtc);
        feed.Jobs = [Make("1", "https://example.com/1")];
        await importer.RefreshAsync(company, default);
        Assert.Null(database.Context.Listings.Single(j => j.Id == "1").ClosedUtc);
    }

    [Fact]
    public async Task FiltersAndDeduplicatesBeforePagination()
    {
        using var database = new TestDatabase<JobApplicationsDbContext>(options => new(options));
        var db = database.Context;
        var feed = new Feed { Jobs = [
            Make("1", "https://example.com/?gh_jid=1"),
            Make("2", "https://example.com/?gh_jid=1&utm_source=test"),
            Make("3", "https://example.com/?gh_jid=2")
        ] };
        await new ListingImporter(feed, db).RefreshAsync(company, default);
        var controller = new DiscoveryController(db, [company]);
        var result = await controller.Search(default, provider: "Ashby", location: "chic",
            level: "Entry-level", company: "Notion", remote: true);
        var json = JsonSerializer.SerializeToElement(Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal(2, json.GetProperty("total").GetInt32());
        Assert.Equal(2, json.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task ReplacedIdDoesNotShowOpenPostingAsClosedAndFirstSeenSurvivesRefresh()
    {
        using var database = new TestDatabase<JobApplicationsDbContext>(options => new(options));
        var db = database.Context;
        var feed = new Feed { Jobs = [Make("1", "https://example.com/jobs/1?utm_source=email")] };
        var importer = new ListingImporter(feed, db);
        await importer.RefreshAsync(company, default);
        feed.Jobs = [Make("2", "https://example.com/jobs/1")];
        await importer.RefreshAsync(company, default);
        var first = db.Listings.Single(j => j.Id == "2").FirstSeenUtc;
        Assert.NotNull(first);
        feed.Jobs = [Make("2", "https://example.com/jobs/1")];
        await importer.RefreshAsync(company, default);
        Assert.Equal(first, db.Listings.Single(j => j.Id == "2").FirstSeenUtc);
        Assert.NotNull(db.Listings.Single(j => j.Id == "1").ClosedUtc);
        var controller = new DiscoveryController(db, [company]);
        foreach (var result in new[] { await controller.Search(default, closed: true),
            await controller.Search(default, since: DateTimeOffset.UtcNow.AddDays(1)) })
        {
            var json = JsonSerializer.SerializeToElement(Assert.IsType<OkObjectResult>(result).Value);
            Assert.Equal(0, json.GetProperty("total").GetInt32());
        }
    }

    [Fact]
    public async Task LookupMatchesOnlyEnabledImportedUrlsAndKeepsJobIds()
    {
        using var database = new TestDatabase<JobApplicationsDbContext>(options => new(options));
        var db = database.Context;
        const string link = "https://example.org/job?gh_jid=3";
        var feed = new Feed { Jobs = [Make("3", link + "&gh_src=abc")] };
        await new ListingImporter(feed, db).RefreshAsync(company, default);
        var controller = new DiscoveryController(db, [company]);
        Assert.IsType<OkObjectResult>(await controller.Lookup(link + "&utm_source=mail#apply", default));
        Assert.IsType<NotFoundResult>(await controller.Lookup(link + "0", default));
        Assert.IsType<NotFoundResult>(await new DiscoveryController(db, []).Lookup(link, default));
        Assert.IsType<BadRequestResult>(await controller.Lookup("file:///private", default));
    }
}
