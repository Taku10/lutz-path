using System.Security.Claims;
using LutzPath.JobApplicationService.Data;
using LutzPath.JobApplicationService.Models;
using LutzPath.ReminderService.Data;
using LutzPath.ReminderService.Models;
using LutzPath.Tests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

public class OwnershipTests
{
    private static IHttpContextAccessor Student(int id)
    {
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id.ToString())], "test");
        return new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } };
    }

    [Fact]
    public async Task StudentsSeeOnlyOwnedJobsAndApplications()
    {
        using var database = new TestDatabase<JobApplicationsDbContext>(o => new(o));
        var db = database.Context;
        db.Jobs.AddRange(new Job { Id = 1, OwnerId = 1 }, new Job { Id = 2, OwnerId = 2 });
        db.Applications.AddRange(new JobApplication { UserId = 1, JobId = 1 }, new JobApplication { UserId = 2, JobId = 2 });
        await db.SaveChangesAsync();
        var options = new DbContextOptionsBuilder<JobApplicationsDbContext>().UseSqlite(db.Database.GetDbConnection()).Options;
        using var student = new JobApplicationsDbContext(options, Student(2));
        Assert.Equal(2, (await student.Jobs.SingleAsync()).Id);
        var application = await student.Applications.SingleAsync();
        Assert.Equal(2, application.UserId);
        Assert.Equal(application.Id, (await student.StatusEvents.SingleAsync()).ApplicationId);
        application.Notes = "Editing notes should not create a status event.";
        await student.SaveChangesAsync();
        application.Status = ApplicationStatus.Accepted;
        await student.SaveChangesAsync();
        var events = await student.StatusEvents.OrderBy(e => e.Id).ToListAsync();
        Assert.Equal(new[] { ApplicationStatus.Saved, ApplicationStatus.Accepted }, events.Select(e => e.Status));
        Assert.All(events, e => Assert.Equal(DateTimeKind.Utc, e.ChangedUtc?.Kind));
        student.Applications.Remove(application);
        await student.SaveChangesAsync();
        Assert.Single(await db.StatusEvents.ToListAsync());
    }

    [Fact]
    public async Task RemindersArePrivate()
    {
        using var database = new TestDatabase<RemindersDbContext>(o => new(o));
        var db = database.Context;
        db.Reminders.AddRange(new Reminder { UserId = 1 }, new Reminder { UserId = 2 });
        await db.SaveChangesAsync();
        var options = new DbContextOptionsBuilder<RemindersDbContext>().UseSqlite(db.Database.GetDbConnection()).Options;
        using var student = new RemindersDbContext(options, Student(1));
        Assert.Equal(1, (await student.Reminders.SingleAsync()).UserId);
    }
}
