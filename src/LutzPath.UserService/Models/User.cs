namespace LutzPath.UserService.Models;

public class User
{
    public int Id { get; set; }
    public string? LoginEmail { get; set; }
    public string? PasswordHash { get; set; }
    public bool IsAdmin { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateOnly? GraduationDate { get; set; }
    public string? Skills { get; set; }
    public string? Interests { get; set; }
    public string? PreferredLocations { get; set; }
    public string? PreferredLevel { get; set; }
}
