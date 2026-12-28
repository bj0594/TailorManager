using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Api.Auth;

// Registers users and logs them in.
public class AuthService
{
    private static readonly string[] KnownRoles = [Roles.FrontDesk, Roles.Workshop, Roles.Admin];

    private readonly IUserRepository _users;
    private readonly PasswordHasher _hasher;
    private readonly IConfiguration _config;

    public AuthService(IUserRepository users, PasswordHasher hasher, IConfiguration config)
    {
        _users = users;
        _hasher = hasher;
        _config = config;
    }

    // Throws InvalidOperationException if the username is taken, and ArgumentException if the role is unknown.
    // The username is the employee's work email on the website (milestone 3), so it is stored without spaces and in
    // small letters, and the login finds it however it is typed.
    public User Register(string username, string password, string firstName, string lastName, string role)
    {
        PasswordRule.Require(password);
        username = Normalize(username);
        if (_users.GetByUsername(username) is not null)
        {
            throw new InvalidOperationException("That email is already registered.");
        }

        if (!KnownRoles.Contains(role))
        {
            throw new ArgumentException($"Unknown role: {role}.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = username,
            PasswordHash = _hasher.Hash(password),
            FirstName = firstName,
            LastName = lastName,
            Role = role
        };
        _users.Add(user);
        return user;
    }

    // Returns a JWT. Throws UnauthorizedAccessException if the username or the password is wrong, or the account is deactivated.
    public string Login(string username, string password)
    {
        var user = _users.GetByUsername(Normalize(username));
        if (user is null || !_hasher.Verify(password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Wrong username or password.");
        }

        // An employee who has left (the admin deactivated them). Only told after the right password.
        if (user.IsDeactivated)
        {
            throw new UnauthorizedAccessException("The account is deactivated. Ask the admin.");
        }

        return CreateToken(user);
    }

    private static string Normalize(string username) => username.Trim().ToLowerInvariant();

    // Creates the JWT a user gets after logging in. Uses the same Jwt settings as the check in Program.cs.
    private string CreateToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.UniqueName, user.Username),
                new Claim("role", user.Role)
            }),
            Issuer = _config["Jwt:Issuer"],
            Audience = _config["Jwt:Audience"],
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
