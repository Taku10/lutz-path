using LutzPath.JobApplicationService.Integrations;
using LutzPath.JobApplicationService.Discovery;
﻿using System.Text.Json.Serialization;
using LutzPath.JobApplicationService.Clients;
using LutzPath.JobApplicationService.Data;
using LutzPath.JobApplicationService.Interfaces;
using LutzPath.JobApplicationService.Services;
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

builder.Services.AddDbContext<JobApplicationsDbContext>(options => options.UseSqlite(sqlite.ConnectionString));
builder.Services.AddScoped<IJobService, JobService>();
builder.Services.AddScoped<IApplicationService, ApplicationService>();

builder.Services.AddHttpClient<IUserServiceClient, UserServiceClient>(client =>
{
    var baseUrl = builder.Configuration["Services:UserService"]
        ?? throw new InvalidOperationException("UserService URL is missing.");
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(5);
}).WithSession();

builder.Services.Configure<GoogleSheetsOptions>(builder.Configuration.GetSection("GoogleSheets"));
builder.Services.AddSingleton<IGoogleSheetsTokenProvider, GoogleSheetsTokenProvider>();
builder.Services.AddHttpClient<IGoogleSheetsReader, GoogleSheetsReader>(client => client.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddScoped<GoogleSheetsPreviewService>();
builder.Services.AddSingleton<GoogleSheetsSyncCoordinator>();
builder.Services.AddHttpClient<IGoogleSheetsIdWriter, GoogleSheetsIdWriter>(client => client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddScoped<GoogleSheetsSyncService>();
builder.Services.AddHostedService<GoogleSheetsSyncWorker>();

builder.Services.AddHttpClient<GreenhouseProvider>();
builder.Services.AddHttpClient<LeverProvider>();
builder.Services.AddHttpClient<AshbyProvider>();
builder.Services.AddHttpClient<SmartRecruitersProvider>();
builder.Services.AddScoped<JobProviderRouter>();
var companies = builder.Configuration.GetSection("Companies").Get<Company[]>() ?? [];
builder.Services.AddScoped<EmployerCatalog>();
builder.Services.AddScoped<Company[]>(services => services.GetRequiredService<JobApplicationsDbContext>()
    .EmployerSources.AsNoTracking().Where(s => s.Enabled).AsEnumerable().Select(s => s.ToCompany()).ToArray());
builder.Services.AddScoped<ListingImporter>();
builder.Services.AddScoped<EmployerSync>();
builder.Services.AddScoped<IJobProvider>(services => new LoggingProvider(
    services.GetRequiredService<JobProviderRouter>(),
    services.GetRequiredService<ILogger<LoggingProvider>>()));
if (builder.Configuration.GetValue<bool>("Discovery:Enabled"))
    builder.Services.AddHostedService<DiscoveryWorker>();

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
    var db = scope.ServiceProvider.GetRequiredService<JobApplicationsDbContext>();
    await db.Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<EmployerCatalog>().SeedAsync(companies);
}

app.MapControllers().RequireAuthorization();
app.Run();
