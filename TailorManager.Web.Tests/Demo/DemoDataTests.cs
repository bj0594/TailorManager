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
    [InlineData("admin@tailor.no")]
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

    [Fact]
    public void Fill_Orders_OneInEachPartOfTheFlow()
    {
        // Act
        DemoData.Fill(_shop);

        // Assert
        var orders = _shop.Orders.ListOrders();
        Assert.Equal(3, orders.Count);
        Assert.Contains(orders, o => o.Status == OrderStatus.InProgress);
        Assert.Contains(orders, o => o.Status == OrderStatus.ReadyForPickup);
        Assert.Contains(orders, o => o.Status == OrderStatus.Submitted);
    }
}
