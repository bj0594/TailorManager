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

    [Fact]
    public async Task PostOrdersMessages_EmptyContent_ReturnsBadRequest()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.SendMessageAsync(order.Id, content: "");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrdersMessages_FrontDesk_ReturnsOk()
    {
        // Arrange: at the counter, Kari tells the customer the fabric has come (milestone 3: both parts send messages)
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await frontDesk.SendMessageAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
