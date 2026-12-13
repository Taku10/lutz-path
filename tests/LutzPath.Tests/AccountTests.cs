using LutzPath.Tests.Infrastructure;
using LutzPath.UserService.Data;
using LutzPath.UserService.Models;
using LutzPath.UserService.Services;

public class AccountTests
{
    [Fact]
    public async Task RegistrationHashesPasswordAndNeverGrantsAdmin()
    {
        using var database = new TestDatabase<UsersDbContext>(options => new(options));
        var accounts = new Accounts(database.Context);
        const string password = "test-only-example";
        var user = await accounts.RegisterAsync("Demo", "Student", "demo@example.org", password);
        Assert.NotNull(user);
        Assert.False(user.IsAdmin);
        Assert.NotEqual(password, user.PasswordHash);
        Assert.Null(await accounts.LoginAsync(user.Email, "incorrect"));
        Assert.NotNull(await accounts.LoginAsync("DEMO@example.org", password));
        Assert.Null(await accounts.RegisterAsync("Other", "Student", "DEMO@example.org", password));
    }

    [Fact]
    public async Task ExistingProfilesCannotBeClaimedByRegistration()
    {
        using var database = new TestDatabase<UsersDbContext>(options => new(options));
        database.Context.Users.Add(new User { Email = "legacy@example.org" });
        await database.Context.SaveChangesAsync();
        var accounts = new Accounts(database.Context);
        Assert.Null(await accounts.RegisterAsync("Other", "Student", "Legacy@example.org", "test-only-example"));
    }
}
