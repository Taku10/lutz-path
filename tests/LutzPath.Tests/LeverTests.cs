using System.Text.Json;
using LutzPath.JobApplicationService.Discovery;

public class LeverTests
{
    private readonly Company zoox = new("Zoox", "zoox", "jobs.lever.co", true, "Lever");
    private const string Id = "0168ad29-2fd8-4c91-865c-b9fff8aa30c1";
    private readonly LeverPosting job = new(Id, "Intern", "https://jobs.lever.co/zoox/" + Id, null);

    [Fact]
    public void IncludesLeverRequirements()
    {
        var posting = job with { DescriptionPlain = "Join us", Lists = [new("Skills", "<li>SQL</li>")] };
        Assert.Equal("Join us\n\nSkills\n\n• SQL", Assert.Single(LeverProvider.Map(zoox, [posting])).Description);
    }

    [Fact]
    public void ReadsLeverJson()
    {
        var json = """
            [{"id":"0168ad29-2fd8-4c91-865c-b9fff8aa30c1","text":"Engineering Intern",
              "hostedUrl":"https://jobs.lever.co/zoox/0168ad29-2fd8-4c91-865c-b9fff8aa30c1",
              "categories":{"location":"Foster City, CA"}}]
            """;
        var jobs = JsonSerializer.Deserialize<List<LeverPosting>>(json, JsonSerializerOptions.Web);
        var listing = Assert.Single(LeverProvider.Map(zoox, jobs));
        Assert.Equal(Id, listing.Id);
        Assert.Equal("Zoox", listing.Company);
        Assert.Equal("Engineering Intern", listing.Title);
        Assert.Equal("Foster City, CA", listing.Location);
    }

    [Fact]
    public void RemovesDuplicatesAndHandlesMissingLocation()
    {
        var listing = Assert.Single(LeverProvider.Map(zoox, [job, job]));
        Assert.Equal("", listing.Location);
    }

    [Theory]
    [InlineData("https://jobs.lever.co/other/123")]
    [InlineData("http://jobs.lever.co/zoox/123")]
    [InlineData("https://jobs.lever.co.example.org/zoox/123")]
    public void RejectsUnexpectedLinks(string url)
    {
        Assert.Empty(LeverProvider.Map(zoox, [job with { HostedUrl = url }]));
    }

    [Fact]
    public void ProvidersCanShareABoardName()
    {
        var greenhouse = zoox with { Provider = "Greenhouse" };
        Assert.NotEqual(greenhouse.BoardKey, zoox.BoardKey);
    }
}
