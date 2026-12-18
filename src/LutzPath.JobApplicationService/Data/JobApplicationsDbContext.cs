using LutzPath.JobApplicationService.Models;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.JobApplicationService.Data;

public class JobApplicationsDbContext : DbContext
{
    public int? Student { get; }

    public JobApplicationsDbContext(DbContextOptions<JobApplicationsDbContext> options, IHttpContextAccessor? accessor = null) : base(options)
    {
        Student = accessor?.HttpContext?.User.StudentId();
    }

    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<EmployerSource> EmployerSources => Set<EmployerSource>();

    public DbSet<ApplicationStatusEvent> StatusEvents => Set<ApplicationStatusEvent>();
    public DbSet<JobApplication> Applications => Set<JobApplication>();
    public DbSet<GoogleSheetBinding> GoogleSheetBindings => Set<GoogleSheetBinding>();
    public DbSet<GoogleSheetSyncState> GoogleSheetSyncStates => Set<GoogleSheetSyncState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Background imports have no HTTP session. Legacy postings are visible to linked students only.
        modelBuilder.Entity<JobApplication>().HasQueryFilter(a => Student == null || a.UserId == Student);
        var events = modelBuilder.Entity<ApplicationStatusEvent>();
        events.HasOne<JobApplication>().WithMany().HasForeignKey(e => e.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        events.HasQueryFilter(e => Student == null || Applications.Any(a => a.Id == e.ApplicationId && a.UserId == Student));
        events.Property(e => e.Status).HasConversion<string>();
        events.Property(e => e.ChangedUtc)
            .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : (DateTime?)null);
        modelBuilder.Entity<Job>().HasQueryFilter(j => Student == null || j.OwnerId == Student ||
            (j.OwnerId == null && Applications.Any(a => a.JobId == j.Id && a.UserId == Student)));
        modelBuilder.Entity<Listing>().HasKey(job => new { job.BoardToken, job.Id });
        modelBuilder.Entity<Listing>().HasIndex(job => job.MatchUrl);
        modelBuilder.Entity<Listing>().Property(job => job.FirstSeenUtc)
            .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : (DateTime?)null);
        modelBuilder.Entity<EmployerSource>().HasIndex(s => new { s.Provider, s.BoardToken }).IsUnique();
        modelBuilder.Entity<GoogleSheetBinding>().HasIndex(e => new { e.SpreadsheetId, e.SheetId, e.SourceId }).IsUnique();
        modelBuilder.Entity<GoogleSheetBinding>().HasIndex(e => new { e.SpreadsheetId, e.SheetId, e.UserId, e.JobId }).IsUnique();
        // Keep bindings as tombstones if a user deletes a record; sync must not recreate it.
        modelBuilder.Entity<GoogleSheetSyncState>().Property(e => e.LastAttemptUtc)
            .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : (DateTime?)null);
        modelBuilder.Entity<GoogleSheetSyncState>().Property(e => e.LastSuccessUtc)
            .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : (DateTime?)null);
        modelBuilder.Entity<Job>().Property(entity => entity.LastAvailabilityCheck)
            .HasConversion(value => value, value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : (DateTime?)null);
        modelBuilder.Entity<JobApplication>().Property(entity => entity.DateApplied)
            .HasConversion(value => value, value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : (DateTime?)null);
        modelBuilder.Entity<JobApplication>().Property(entity => entity.InterviewDate)
            .HasConversion(value => value, value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : (DateTime?)null);

        modelBuilder.Entity<JobApplication>()
            .HasOne<Job>()
            .WithMany()
            .HasForeignKey(application => application.JobId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<JobApplication>().Property(application => application.Status)
            .HasConversion<string>();
        modelBuilder.Entity<JobApplication>().HasIndex(application => application.UserId);
    }
}
