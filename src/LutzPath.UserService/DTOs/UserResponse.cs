namespace LutzPath.UserService.DTOs;

public record UserResponse(
    int Id,
    string FirstName,
    string LastName,
    string Email,
    DateOnly? GraduationDate,
    string? Skills,
    string? Interests,
    string? PreferredLocations,
    string? PreferredLevel);
