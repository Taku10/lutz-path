using LutzPath.ReminderService.Models;
using Microsoft.EntityFrameworkCore;

namespace LutzPath.ReminderService.Data;

public class RemindersDbContext : DbContext
{
    private int? Student { get; }
    public RemindersDbContext(DbContextOptions<RemindersDbContext> options, IHttpContextAccessor? accessor = null) : base(options)
    {
        Student = accessor?.HttpContext?.User.StudentId();
    }

    public DbSet<Reminder> Reminders => Set<Reminder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Reminder>().HasQueryFilter(r => Student == null || r.UserId == Student);
        modelBuilder.Entity<Reminder>().Property(entity => entity.DueDate)
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        modelBuilder.Entity<Reminder>().HasIndex(reminder => reminder.UserId);
    }
}
