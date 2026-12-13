using LutzPath.JobApplicationService.Discovery;
using LutzPath.JobApplicationService.Data;
using LutzPath.Tests.Infrastructure;
using LutzPath.JobApplicationService.Models;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;

public class DiscoveryTests
{
    private readonly Posting job = new(1, " Developer ", null, "https://stripe.com/jobs/1");

    [Fact]
    public void ReadsGreenhouseJson()
    {
        var json = """{"jobs":[{"id":42,"title":"Intern","location":{"name":"Chicago"},"absolute_url":"https://stripe.com/jobs/42"}]}""";
        var board = JsonSerializer.Deserialize<Board>(json, JsonSerializerOptions.Web);
        var result = Assert.Single(GreenhouseProvider.Map(board));
        Assert.Equal("Chicago", result.Location);
        Assert.Equal(42L, result.Id);
    }

    [Fact]
    public void RemovesDuplicates()
    {
        Assert.Single(GreenhouseProvider.Map(new Board([job, job])));
    }

    [Fact]
    public void HandlesMissingLocation()
    {
        var result = Assert.Single(GreenhouseProvider.Map(new Board([job])));
        Assert.Equal("", result.Location);
        Assert.Equal("Developer", result.Title);
    }

    [Fact]
    public void SkipsBlankTitles()
    {
        Assert.Empty(GreenhouseProvider.Map(new Board([job with { Title = " " }])));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://stripe.com.example.org")]
    [InlineData("http://stripe.com")]
    public void RejectsUnexpectedLinks(string url)
    {
        Assert.Empty(GreenhouseProvider.Map(new Board([job with { Url = url }])));
    }

    private class FakeProvider : IJobProvider
    {
        public int Calls { get; private set; }
        public Task<List<Listing>> FetchAsync(CancellationToken token)
        {
            Calls++;
            return Task.FromResult(new List<Listing>());
        }
    }

    [Fact]
    public async Task EmptyFeedPreservesPreviousCatalog()
    {
        using var database = new TestDatabase<JobApplicationsDbContext>(options => new(options));
        var db = database.Context;
        db.Listings.AddRange(GreenhouseProvider.Map(new Board([job])));
        await db.SaveChangesAsync();
        var importer = new ListingImporter(new FakeProvider(), db);

        await Assert.ThrowsAsync<InvalidDataException>(() => importer.RefreshAsync(CancellationToken.None));
        Assert.Equal("Developer", Assert.Single(db.Listings).Title);
    }

    [Fact]
    public async Task LoggingCallsProviderOnce()
    {
        var fake = new FakeProvider();
        var provider = new LoggingProvider(fake, NullLogger<LoggingProvider>.Instance);
        await provider.FetchAsync(CancellationToken.None);
        Assert.Equal(1, fake.Calls);
    }
}
