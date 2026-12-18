using LutzPath.JobApplicationService.Discovery;
using LutzPath.Tests.Infrastructure;
using System.Net.Http.Json;

public class SmartRecruitersTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ImportsCompleteUSBoardsAndRejectsTruncatedResults(bool complete)
    {
        var offset = 0;
        using var client = new HttpClient(new StubHttpMessageHandler((req, _) =>
        {
            Assert.Equal($"https://api.smartrecruiters.com/v1/companies/Demo/postings?limit=100&country=us&offset={offset}", req.RequestUri!.AbsoluteUri);
            var post = new { id = (offset + 1).ToString(), name = "Engineer", location = new { country = "us", remote = true, hybrid = offset > 0 } };
            return Task.FromResult(new HttpResponseMessage
            {
                Content = JsonContent.Create(new { offset = offset++, totalFound = 2,
                    content = complete || offset == 1 ? new[] { post } : [] })
            });
        }));
        var company = new Company("Demo", "Demo", "jobs.smartrecruiters.com", true, "SmartRecruiters");
        var fetch = new SmartRecruitersProvider(client).FetchAsync(company, default);
        if (!complete)
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => fetch);
            return;
        }
        var jobs = await fetch;
        Assert.Equal(2, jobs.Count);
        Assert.True(jobs[0].Remote);
        Assert.False(jobs[1].Remote);
        Assert.Equal("https://jobs.smartrecruiters.com/Demo/2", jobs[1].JobUrl);
    }
}
