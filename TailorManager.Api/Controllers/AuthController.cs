using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TailorManager.Api.Auth;
using TailorManager.Core.Repository;

namespace TailorManager.Api.Controllers;

// Register, log in and /auth/me (api.md). The errors from AuthService become 409, 400 and 401 in DomainExceptionFilter.
[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly IConfiguration _configuration;
    private readonly IUserRepository _users;

    public AuthController(AuthService authService, IConfiguration configuration, IUserRepository users)
    {
        _authService = authService;
        _configuration = configuration;
        _users = users;
    }

    // Registration is closed (§6, milestone 3), so nobody can give themselves access to the customers.
    // The very first employee registers without a token. Auth:OpenRegistration=true opens it, for the tests.
    // The endpoint is open to everyone, and checks the token itself: the authentication reads it on every request.
    [HttpPost("register")]
    public IActionResult Register(RegisterRequest request)
    {
        var loggedIn = User.Identity?.IsAuthenticated == true;
        if (!_configuration.GetValue<bool>("Auth:OpenRegistration") && !loggedIn && _users.HasAny())
        {
            return Unauthorized("Log in to register an employee.");
        }
        var user = _authService.Register(request.Username, request.Password, request.FirstName, request.LastName, request.Role);
        return StatusCode(StatusCodes.Status201Created, new { user.Id, user.Username });
    }

    [HttpPost("login")]
    public IActionResult Login(LoginRequest request) => Ok(new { token = _authService.Login(request.Username, request.Password) });

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me() => Ok(User.Claims.Select(c => new { c.Type, c.Value }));
}
