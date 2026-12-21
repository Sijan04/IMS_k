using IMS.Api.Services;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IMS.Api.Controllers;

[Route("api/auth")]
public class AuthController : ImsControllerBase
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) => _auth = auth;

    // POST api/auth/login  -> JWT token for the user (send it as "Authorization: Bearer <token>")
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginRequestDto request) =>
        await _auth.LoginAsync(request) is { } response ? response : Unauthorized("Wrong username or password.");

    // GET api/auth/me  -> who am I (from the token)
    [HttpGet("me")]
    public IActionResult Me() => Ok(new
    {
        username = User.Identity?.Name,
        role = User.FindFirstValue(ClaimTypes.Role),
        displayName = User.FindFirstValue("display_name")
    });
}
