using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using LutzPath.UserService.Models;
using LutzPath.UserService.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LutzPath.UserService.Controllers;

public record Registration([Required, StringLength(100)] string FirstName,
    [Required, StringLength(100)] string LastName, [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128, MinimumLength = 12)] string Password);
public record LoginRequest([Required, StringLength(254)] string Email, [Required, StringLength(128)] string Password);

[ApiController, Route("api/users/account")]
public class AccountController(Accounts accounts) : ControllerBase
{
    [HttpPost("register"), AllowAnonymous, EnableRateLimiting("signin")]
    public async Task<IActionResult> Register(Registration request)
    {
        var account = await accounts.RegisterAsync(request.FirstName, request.LastName, request.Email, request.Password);
        if (account == null) return Problem(statusCode: 409, detail: "Email unavailable. Sign in or contact the local administrator.");
        return await StartSession(account);
    }

    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("signin")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var account = await accounts.LoginAsync(request.Email, request.Password);
        if (account == null) return Problem(statusCode: 401, detail: "Email or password incorrect.");
        return await StartSession(account);
    }

    private async Task<IActionResult> StartSession(User account)
    {
        var identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()));
        identity.AddClaim(new Claim(ClaimTypes.Role, account.IsAdmin ? "Admin" : "Student"));
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        return NoContent();
    }

    [HttpGet("session"), AllowAnonymous]
    public IActionResult Current() => Ok(new { id = User.StudentId(), admin = User.IsInRole("Admin") });

    [HttpPost("logout"), AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }
}
