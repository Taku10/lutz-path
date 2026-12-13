using LutzPath.JobApplicationService.Discovery;

namespace LutzPath.JobApplicationService.Models;

public class EmployerSource
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Provider { get; set; }
    public required string BoardToken { get; set; }
    public required string JobHost { get; set; }
    public bool Enabled { get; set; } = true;
    public DateTimeOffset? LastSuccess { get; set; }
    public bool LastAttemptFailed { get; set; }

    public Company ToCompany() => new(Name, BoardToken, JobHost, Enabled, Provider);
}
