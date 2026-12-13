using LutzPath.JobApplicationService.Discovery;
using LutzPath.JobApplicationService.Data;
using LutzPath.Tests.Infrastructure;
using LutzPath.JobApplicationService.Models;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

public class DiscoveryTests
{
    private readonly Company stripe = new("Stripe", "stripe", "stripe.com", true);
    private readonly Posting job = new(1, " Developer ", null, "https://stripe.com/jobs/1");

    [Fact]
    public void ReadsGreenhouseJson()
    {
        var json = """{"jobs":[{"id":42,"title":"Intern","location":{"name":"Chicago"},"absolute_url":"https://stripe.com/jobs/42"}]}""";
        var board = JsonSerializer.Deserialize<Board>(json, JsonSerializerOptions.Web);
        var result = Assert.Single(GreenhouseProvider.Map(stripe, board));
        Assert.Equal("Chicago", result.Location);
        Assert.Equal("42", result.Id);
    }

    [Fact]
    public void RemovesDuplicates()
    {
        Assert.Single(GreenhouseProvider.Map(stripe, new Board([job, job])));
    }

    [Fact]
    public void HandlesMissingLocation()
    {
        var result = Assert.Single(GreenhouseProvider.Map(stripe, new Board([job])));
        Assert.Equal("", result.Location);
        Assert.Equal("Developer", result.Title);
    }

    [Fact]
    public void SkipsBlankTitles()
    {
        Assert.Empty(GreenhouseProvider.Map(stripe, new Board([job with { Title = " " }])));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://stripe.com.example.org")]
    [InlineData("http://stripe.com")]
    public void RejectsUnexpectedLinks(string url)
    {
        Assert.Empty(GreenhouseProvider.Map(stripe, new Board([job with { Url = url }])));
    }

    private class FakeProvider : IJobProvider
    {
        public int Calls { get; private set; }
        public Task<List<Listing>> FetchAsync(Company company, CancellationToken token)
        {
            Calls++;
            return Task.FromResult(new List<Listing>());
        }
    }

    private class TwoBoards : IJobProvider
    {
        public Task<List<Listing>> FetchAsync(Company company, CancellationToken token)
        {
            if (company.BoardToken == "stripe") throw new HttpRequestException();
            var posting = new Posting(1, "Intern", null, "https://job-boards.greenhouse.io/discord/jobs/1");
            return Task.FromResult(GreenhouseProvider.Map(company, new Board([posting])));
        }
    }

    [Fact]
    public async Task FailedBoardKeepsItsJobsAndNextBoardCanUseTheSameId()
    {
        using var database = new TestDatabase<JobApplicationsDbContext>(options => new(options));
        var db = database.Context;
        db.Listings.AddRange(GreenhouseProvider.Map(stripe, new Board([job])));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var discord = new Company("Discord", "discord", "job-boards.greenhouse.io", true);
        await new EmployerCatalog(db).SeedAsync([stripe, discord]);
        using var services = new ServiceCollection()
            .AddSingleton(db)
            .AddLogging()
            .AddScoped<EmployerSync>()
            .AddSingleton<IJobProvider>(new TwoBoards())
            .AddScoped<ListingImporter>()
            .BuildServiceProvider();
        using var worker = new DiscoveryWorker(
            services.GetRequiredService<IServiceScopeFactory>(), NullLogger<DiscoveryWorker>.Instance);
        await worker.RefreshAllAsync(CancellationToken.None);

        var jobs = await db.Listings.AsNoTracking().ToListAsync();
        Assert.Equal(2, jobs.Count);
        Assert.Contains(jobs, j => j.Company == "Stripe" && j.Title == "Developer");
        Assert.Contains(jobs, j => j.Company == "Discord" && j.Title == "Intern");
        var sources = await db.EmployerSources.AsNoTracking().ToListAsync();
        Assert.True(sources.Single(s => s.Name == "Stripe").LastAttemptFailed);
        Assert.NotNull(sources.Single(s => s.Name == "Discord").LastSuccess);
    }

    [Fact]
    public async Task UpgradeKeepsExistingStripeJobs()
    {
        using var database = new TestDatabase<JobApplicationsDbContext>(options => new(options));
        var db = database.Context;
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261213065407_AddDiscoveryListings");
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO Listings (Id, Title, Location, JobUrl) VALUES (1, 'Developer', '', 'https://stripe.com/jobs/1')");
        await migrator.MigrateAsync();
        var listing = await db.Listings.SingleAsync();
        Assert.Equal("Stripe", listing.Company);
        Assert.Equal("1", listing.Id);
        Assert.Equal("stripe", listing.BoardToken);
    }

    [Fact]
    public async Task EmptyFeedPreservesPreviousCatalog()
    {
        using var database = new TestDatabase<JobApplicationsDbContext>(options => new(options));
        var db = database.Context;
        db.Listings.AddRange(GreenhouseProvider.Map(stripe, new Board([job])));
        await db.SaveChangesAsync();
        var importer = new ListingImporter(new FakeProvider(), db);

        await Assert.ThrowsAsync<InvalidDataException>(() => importer.RefreshAsync(stripe, CancellationToken.None));
        Assert.Equal("Developer", Assert.Single(db.Listings).Title);
    }

    [Fact]
    public async Task LoggingCallsProviderOnce()
    {
        var fake = new FakeProvider();
        var provider = new LoggingProvider(fake, NullLogger<LoggingProvider>.Instance);
        await provider.FetchAsync(stripe, CancellationToken.None);
        Assert.Equal(1, fake.Calls);
    }
}
