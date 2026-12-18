namespace LutzPath.JobApplicationService.Models;

public class ApplicationStatusEvent
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public ApplicationStatus Status { get; set; }
    public DateTime? ChangedUtc { get; set; }
}
