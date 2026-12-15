using TailorManager.Core;
using TailorManager.Web.Api;
using TailorManager.Web.Demo;

namespace TailorManager.Web.Tests;

// The live demo starts like the API's demo data: Kari and Ola, and three customers with an order each.
public class DemoDataTests
{
    private readonly DemoShop _shop = new();

    [Theory]
    [InlineData("kari@tailor.no")]
    [InlineData("ola@tailor.no")]
    public async Task Fill_DemoEmployee_CanLogIn(string email)
    {
        // Arrange
        DemoData.Fill(_shop);
        var auth = new DemoAuthClient(_shop, new TokenStore());

        // Act
        var loggedIn = await auth.LoginAsync(email, "Demo-1234");

        // Assert
        Assert.True(loggedIn);
    }
}
