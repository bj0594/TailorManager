using System.ComponentModel.DataAnnotations;

namespace TailorManager.Api.Auth;

// POST /auth/login. A missing field gives 400 from [ApiController], before AuthService is called.
public record LoginRequest([Required] string Username, [Required] string Password);
