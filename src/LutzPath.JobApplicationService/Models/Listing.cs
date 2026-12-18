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
    [System.Text.Json.Serialization.JsonIgnore]
    public string? Description { get; set; }
    public string? MatchUrl { get; set; }
    public string? Level { get; set; }
    public bool Remote { get; set; }
    public DateTime? FirstSeenUtc { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool MissingLastRefresh { get; set; }
    public DateTime? ClosedUtc { get; set; }
}
