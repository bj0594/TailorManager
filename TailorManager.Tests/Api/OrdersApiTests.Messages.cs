using System.Net;

namespace TailorManager.Tests;

// POST /orders/{orderId}/messages (api.md, milestone 2). The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Fact]
    public async Task PostOrdersMessages_Sms_ReturnsTheQueuedMessage()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.SendMessageAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var message = Assert.Single((await response.ReadOrderAsync()).Communications);
        Assert.Equal("Queued", message.Outcome);
        Assert.Equal(Examples.CustomerPhone, message.Address);
    }
}
