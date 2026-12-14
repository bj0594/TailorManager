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

    public Task<bool> LoginAsync(string username, string password) => throw new NotImplementedException();

    // null is no error, like AuthClient.
    public Task<string?> RegisterAsync(string username, string password, string firstName, string lastName, string role)
    {
        return Task.FromResult<string?>(null);
    }
}
