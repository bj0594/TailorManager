using System.Net;

namespace TailorManager.Tests;

// POST /orders/{orderId}/cancel and PATCH …/due-date (api.md, milestone 3). The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Fact]
    public async Task PostOrdersCancel_FrontDesk_ReturnsOkWithCancelled()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await frontDesk.CancelOrderAsync(order.Id);

        // Assert
        Assert.Equal("Cancelled", (await response.ReadOrderAsync()).Status);
    }
}
