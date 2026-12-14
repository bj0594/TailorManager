using TailorManager.Core;
using TailorManager.Web.Api;

namespace TailorManager.Web.Demo;

// Logs in and registers without the API, for the live demo. The employees live in memory in this browser tab.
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
        var user = _shop.Users.GetByUsername(username);
        if (user is null || user.PasswordHash != password)
        {
            return Task.FromResult(false);
        }

        // There is no JWT in the demo. The token is the username, which DemoShop.Employee finds the employee by.
        _tokens.Token = user.Username;
        _tokens.Role = user.Role;
        return Task.FromResult(true);
    }

    // null is no error, like AuthClient.
    public Task<string?> RegisterAsync(string username, string password, string firstName, string lastName, string role)
    {
        _shop.Users.Add(new User { Id = Guid.NewGuid(), Username = username, PasswordHash = password, FirstName = firstName, LastName = lastName, Role = role });
        return Task.FromResult<string?>(null);
    }
}
