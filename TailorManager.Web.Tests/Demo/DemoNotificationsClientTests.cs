using TailorManager.Web.Demo;

namespace TailorManager.Web.Tests;

// The notifications without the API. Ola gets one when Kari takes over his order.
public class DemoNotificationsClientTests : DemoTestBase
{
    private readonly DemoNotificationsClient _client;

    public DemoNotificationsClientTests()
    {
        _client = new DemoNotificationsClient(_shop, _tokens);
    }

    [Fact]
    public async Task ListNotificationsAsync_OrderTakenOver_ReturnsIt()
    {
        // Arrange
        var order = AddStartedOrder();
        _shop.Orders.AssignToMe(order.Id, _kari);
        LogIn(_ola);

        // Act
        var notifications = await _client.ListNotificationsAsync();

        // Assert
        var notification = Assert.Single(notifications);
        Assert.Equal("OrderTakenOver", notification.Type);
        Assert.Equal(order.OrderNumber, notification.OrderNumber);
    }
}
