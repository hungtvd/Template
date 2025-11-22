using Microsoft.AspNetCore.Mvc;
using Template.Modules.Auth.Dtos;
using Template.Modules.Auth.Services;

namespace Template.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var token = await _auth.LoginAsync(dto);
        if (token == null) return Unauthorized();
        return Ok(token);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] Template.Modules.Auth.Dtos.RefreshRequest dto)
    {
        var token = await _auth.RefreshAsync(dto);
        if (token == null) return Unauthorized();
        return Ok(token);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        // For JWT stateless, simply respond OK. If you implement token revocation, call service here.
        var userId = User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (userId != null) await _auth.LogoutAsync(userId);
        return Ok();
    }
}
