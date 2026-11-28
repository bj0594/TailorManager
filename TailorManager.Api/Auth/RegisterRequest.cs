using System.ComponentModel.DataAnnotations;

namespace TailorManager.Api.Auth;

// POST /auth/register. Role is FrontDesk or Workshop (Roles). A missing field gives 400 from [ApiController].
public record RegisterRequest(
    [Required] string Username,
    [Required] string Password,
    [Required] string FirstName,
    [Required] string LastName,
    [Required] string Role);
