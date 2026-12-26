using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TailorManager.Api.Auth;
using TailorManager.Core;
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

    // The endpoint is open to everyone, and CanRegister checks the token itself.
    [HttpPost("register")]
    public IActionResult Register(RegisterRequest request)
    {
        if (!CanRegister())
        {
            return Unauthorized("Log in to register an employee.");
        }
        if (request.Role == Roles.Admin && !CanRegisterAdmin())
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Only an admin can register an admin.");
        }
        if (!CanRegisterEmployees())
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Only the admin can register employees.");
        }
        var user = _authService.Register(request.Username, request.Password, request.FirstName, request.LastName, request.Role);
        return StatusCode(StatusCodes.Status201Created, new { user.Id, user.Username });
    }

    // At most Auth:LoginPermitLimit tries a minute from one address (Program.cs), then 429.
    [EnableRateLimiting(LoginLimit.Policy)]
    [HttpPost("login")]
    public IActionResult Login(LoginRequest request) => Ok(new { token = _authService.Login(request.Username, request.Password) });

    // Open to everyone: the website asks before it shows Register, which is only for the very first employee.
    [HttpGet("registration")]
    public IActionResult Registration() => Ok(new RegistrationResponse(IsRegistrationOpen()));

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me() => Ok(User.Claims.Select(c => new { c.Type, c.Value }));

    // An admin registers the next admin. A shop without an admin yet (a new shop, or one from before the Admin role)
    // gets its first one from any employee who can register.
    private bool CanRegisterAdmin() =>
        User.IsInRole(Roles.Admin) || _users.GetByRole(Roles.Admin).Count == 0;

    // When the shop has an admin, only the admin adds employees (milestone 4). A shop without one keeps the rule from
    // milestone 3 until it gets its first admin. Without a token, CanRegister has decided already.
    private bool CanRegisterEmployees() =>
        User.Identity?.IsAuthenticated != true || User.IsInRole(Roles.Admin) || _users.GetByRole(Roles.Admin).Count == 0;

    // Registration is closed (§6, milestone 3), so nobody can give themselves access to the customers:
    // a logged-in employee registers the new one. The very first employee registers without a token.
    // Auth:OpenRegistration=true opens it, for the tests. The authentication reads the token on every request,
    // so User is the logged-in employee here too, although the endpoint has no [Authorize].
    private bool CanRegister() => IsRegistrationOpen() || User.Identity?.IsAuthenticated == true;

    // Without a token: the very first employee, or Auth:OpenRegistration in the tests.
    private bool IsRegistrationOpen() =>
        _configuration.GetValue<bool>("Auth:OpenRegistration") || !_users.HasAny();
}
