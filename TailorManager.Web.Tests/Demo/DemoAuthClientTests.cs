using TailorManager.Web.Demo;
using Roles = TailorManager.Web.Api.Roles;

namespace TailorManager.Web.Tests;

// The live demo logs in and registers without the API. The rules are the same as in AuthService and AuthController.
public class DemoAuthClientTests : DemoTestBase
{
    private readonly DemoAuthClient _client;

    public DemoAuthClientTests()
    {
        _client = new DemoAuthClient(_shop, _tokens);
    }

    [Fact]
    public async Task RegisterAsync_LoggedIn_ReturnsNoError()
    {
        // Arrange
        LogIn(_kari);

        // Act
        var error = await _client.RegisterAsync("per@tailor.no", "Secret-123", "Per", "Berg", Roles.Workshop);

        // Assert
        Assert.Null(error);
    }
}
