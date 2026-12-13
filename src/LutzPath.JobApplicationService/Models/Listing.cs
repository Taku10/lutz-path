namespace LutzPath.JobApplicationService.Models;

// A public listing becomes a personal job only when a student saves it.
public class Listing
{
    public required string Id { get; set; }
    public required string BoardToken { get; set; }
    public required string Company { get; set; }
    public required string Title { get; set; }
    public required string Location { get; set; }
    public required string JobUrl { get; set; }
}
