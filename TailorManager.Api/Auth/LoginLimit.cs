namespace TailorManager.Api.Auth;

// The name of the rate limit on POST /auth/login (Program.cs). AuthController uses it in [EnableRateLimiting].
public static class LoginLimit
{
    public const string Policy = "login";
}
