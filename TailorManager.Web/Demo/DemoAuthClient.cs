using TailorManager.Web.Api;

namespace TailorManager.Web.Demo;

// Logs in and registers without the API, for the live demo. The employees live in memory in this browser tab.
public class DemoAuthClient : IAuthClient
{
    public DemoAuthClient(DemoShop shop, TokenStore tokens)
    {
    }

    public Task<bool> LoginAsync(string username, string password) => throw new NotImplementedException();

    public Task<string?> RegisterAsync(string username, string password, string firstName, string lastName, string role) =>
        throw new NotImplementedException();
}
