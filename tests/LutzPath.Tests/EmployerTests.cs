using LutzPath.JobApplicationService.Controllers;
using LutzPath.JobApplicationService.Data;
using LutzPath.JobApplicationService.Discovery;
using LutzPath.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

public class EmployerTests
{
    [Fact]
    public async Task RestartPreservesDisabledSources()
    {
        using var database = new TestDatabase<JobApplicationsDbContext>(options => new(options));
        var catalog = new EmployerCatalog(database.Context);
        var controller = new EmployersController(database.Context);
        var stripe = new Company("Stripe", "stripe", "stripe.com", true);
        await catalog.SeedAsync([stripe]);
        var source = Assert.Single(await controller.Get(default));
        await controller.SetEnabled(source.Id, false, default);
        await catalog.SeedAsync([stripe]);
        Assert.False(Assert.Single(await controller.Get(default)).Enabled);
    }

    [Fact]
    public async Task AddSetsProviderHostAndRejectsDuplicateBoard()
    {
        using var database = new TestDatabase<JobApplicationsDbContext>(options => new(options));
        var controller = new EmployersController(database.Context);
        var request = new NewEmployer("Demo", "Lever", "demo");
        Assert.IsType<OkObjectResult>(await controller.Add(request, default));
        Assert.Equal("jobs.lever.co", Assert.Single(await controller.Get(default)).JobHost);
        var duplicate = Assert.IsType<ObjectResult>(await controller.Add(request, default));
        Assert.Equal(409, duplicate.StatusCode);
    }
}
