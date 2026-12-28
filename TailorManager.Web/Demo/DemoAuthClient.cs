using System.Security.Cryptography;
using System.Text;
using TailorManager.Core;
using TailorManager.Web.Api;
using Roles = TailorManager.Web.Api.Roles;

namespace TailorManager.Web.Demo;

// Logs in and registers without the API, for the live demo. The employees live in memory in this browser tab.
// The rules are the same as in AuthService and AuthController: the email is stored without spaces and in small letters,
// it can be registered once, and only a logged-in employee registers a new one: the admin, when the shop has one (milestone 4).
public class DemoAuthClient : IAuthClient
{
    private readonly DemoShop _shop;
    private readonly TokenStore _tokens;

    public DemoAuthClient(DemoShop shop, TokenStore tokens)
    {
        _shop = shop;
        _tokens = tokens;
    }

    public Task<bool> LoginAsync(string username, string password)
    {
        var user = _shop.Users.GetByUsername(Normalize(username));
        if (user is null || user.PasswordHash != Hash(password) || user.IsDeactivated)
        {
            return Task.FromResult(false);
        }

        // There is no JWT in the demo. The token is the username, which DemoShop.Employee finds the employee by.
        _tokens.Token = user.Username;
        _tokens.Role = user.Role;
        _tokens.IsAdmin = user.Role == Roles.Admin;
        _tokens.Username = user.Username;
        _tokens.UserId = user.Id;
        return Task.FromResult(true);
    }

    // null is no error, like AuthClient.
    public Task<string?> RegisterAsync(string username, string password, string firstName, string lastName, string role)
    {
        if (!_tokens.IsLoggedIn)
        {
            return Task.FromResult<string?>("Log in to register an employee.");
        }
        if (!_tokens.IsAdmin && _shop.Users.GetByRole(Roles.Admin).Count > 0)
        {
            return Task.FromResult<string?>("Only the admin can register employees.");
        }

        if (PasswordRule.Problem(password) is { } problem)
        {
            return Task.FromResult<string?>(problem);
        }

        username = Normalize(username);
        if (_shop.Users.GetByUsername(username) is not null)
        {
            return Task.FromResult<string?>("That email is already registered.");
        }

        _shop.Users.Add(new User { Id = Guid.NewGuid(), Username = username, PasswordHash = Hash(password), FirstName = firstName, LastName = lastName, Role = role });
        return Task.FromResult<string?>(null);
    }

    // Like GET /auth/registration: open only while the shop has no employees. The demo always has some.
    public Task<bool> IsRegistrationOpenAsync() => Task.FromResult(!_shop.Users.HasAny());

    // The email without spaces and in small letters, like AuthService stores it.
    private static string Normalize(string username) => username.Trim().ToLowerInvariant();

    // SHA-256 is enough here, because the demo employees only live in this tab. The API uses PasswordHasher.
    public static string Hash(string password) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
}
