using LutzPath.UserService.Data;
using LutzPath.UserService.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.UserService.Services;

public class Accounts(UsersDbContext db)
{
    private readonly PasswordHasher<User> hasher = new();

    public async Task<User?> RegisterAsync(string first, string last, string email, string password)
    {
        var login = email.Trim().ToUpperInvariant();
        if (await db.Users.AnyAsync(u => u.LoginEmail == login || u.Email.Trim().ToUpper() == login)) return null;
        var user = new User { FirstName = first.Trim(), LastName = last.Trim(), Email = email.Trim(), LoginEmail = login };
        user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.Add(user);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            return null;
        }
        return user;
    }

    public async Task<User?> LoginAsync(string email, string password)
    {
        var login = email.Trim().ToUpperInvariant();
        var user = await db.Users.SingleOrDefaultAsync(u => u.LoginEmail == login);
        if (user?.PasswordHash == null) return null;
        return hasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed
            ? null : user;
    }

    public async Task SetupAsync(string command, int id)
    {
        var user = await db.Users.SingleAsync(u => u.Id == id);
        Console.WriteLine($"Profile {id} ({user.Email})");
        if (command == "grant-admin")
        {
            if (user.PasswordHash == null) throw new InvalidOperationException("Activate this profile first.");
            user.IsAdmin = true;
        }
        else
        {
            if (user.PasswordHash != null) throw new InvalidOperationException("Already activated.");
            Console.Write("New password (12 to 128 characters): ");
            var password = "";
            while (true)
            {
                var key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Enter) break;
                if (key.Key == ConsoleKey.Backspace && password.Length > 0) password = password[..^1];
                if (!char.IsControl(key.KeyChar)) password += key.KeyChar;
            }
            if (password.Length is < 12 or > 128 || string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException("Invalid password length.");
            user.LoginEmail = user.Email.Trim().ToUpperInvariant();
            user.PasswordHash = hasher.HashPassword(user, password);
        }
        await db.SaveChangesAsync();
        Console.WriteLine("Account updated. Sign in again.");
    }
}
