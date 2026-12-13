using System.Text.Json.Serialization;
using LutzPath.ReminderService.Clients;
using LutzPath.ReminderService.Data;
using LutzPath.ReminderService.Interfaces;
using LutzPath.ReminderService.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddSessions();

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

builder.Services.AddDbContext<RemindersDbContext>(options => options.UseSqlite(sqlite.ConnectionString));
builder.Services.AddScoped<IReminderService, ReminderService>();

builder.Services.AddHttpClient<IApplicationServiceClient, ApplicationServiceClient>(client =>
{
    var baseUrl = builder.Configuration["Services:JobApplicationService"]
        ?? throw new InvalidOperationException("JobApplicationService URL is missing.");
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(5);
}).WithSession();

var app = builder.Build();

app.UseExceptionHandler();
app.UseSessions();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Suitable for this single-instance learning project; apply this service's migrations only.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RemindersDbContext>();
    await db.Database.MigrateAsync();
}

app.MapControllers().RequireAuthorization();
app.Run();
