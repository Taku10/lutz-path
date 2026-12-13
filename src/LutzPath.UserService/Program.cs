using System.Text.Json.Serialization;
using LutzPath.UserService.Data;
using LutzPath.UserService.Interfaces;
using LutzPath.UserService.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddSessions();
builder.Services.AddScoped<LutzPath.UserService.Services.Accounts>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("signin", context => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

// Resolve relative database paths from this API's content root, not the terminal's directory.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("The database connection string is missing.");
var sqlite = new SqliteConnectionStringBuilder(connectionString);
if (!Path.IsPathRooted(sqlite.DataSource) && sqlite.DataSource != ":memory:")
{
    sqlite.DataSource = Path.Combine(builder.Environment.ContentRootPath, sqlite.DataSource);
}

builder.Services.AddDbContext<UsersDbContext>(options => options.UseSqlite(sqlite.ConnectionString));
builder.Services.AddScoped<IUserService, UserService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseRateLimiter();
app.UseSessions();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Suitable for this single-instance learning project; apply this service's migrations only.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
    await db.Database.MigrateAsync();
    if (args is ["list-profiles"])
    {
        foreach (var user in await db.Users.OrderBy(u => u.Id).Select(u => new { u.Id, u.Email }).ToListAsync())
            Console.WriteLine($"Profile {user.Id}: {user.Email}");
        return;
    }
    if (args.Length == 2 && args[0] is "activate" or "grant-admin")
    {
        await scope.ServiceProvider.GetRequiredService<LutzPath.UserService.Services.Accounts>()
            .SetupAsync(args[0], int.Parse(args[1]));
        return;
    }
}

app.MapControllers().RequireAuthorization();
app.Run();
