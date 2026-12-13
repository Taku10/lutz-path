using LutzPath.UserService.DTOs;
using Microsoft.AspNetCore.DataProtection;
using LutzPath.UserService.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LutzPath.UserService.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly IUserService _service;

    public UsersController(IUserService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<UserResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var profile = await _service.GetByIdAsync(User.StudentId(), cancellationToken);
        return profile == null ? Unauthorized() : Ok(new[] { profile });
    }

    [HttpGet("{id:int:min(1)}/exists"), Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public async Task<IActionResult> Exists(int id, [FromServices] IDataProtectionProvider keys, CancellationToken token)
    {
        if (!Request.Headers.TryGetValue("X-User-Check", out var proof)) return Unauthorized();
        try
        {
            var protector = keys.CreateProtector("LutzPath.UserExists").ToTimeLimitedDataProtector();
            if (protector.Unprotect(proof.ToString()) != id.ToString()) return Unauthorized();
        }
        catch (System.Security.Cryptography.CryptographicException) { return Unauthorized(); }
        return await _service.GetByIdAsync(id, token) == null ? NotFound() : Ok();
    }

    [HttpGet("{id:int:min(1)}")]
    public async Task<ActionResult<UserResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        if (id != User.StudentId()) return NotFound();
        var result = await _service.GetByIdAsync(id, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("{id:int:min(1)}")]
    public async Task<ActionResult<UserResponse>> Update(int id, UserRequest request, CancellationToken cancellationToken)
    {
        if (id != User.StudentId()) return NotFound();
        var current = await _service.GetByIdAsync(id, cancellationToken);
        if (current == null || current.Email != request.Email) return BadRequest();
        var result = await _service.UpdateAsync(id, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

}
