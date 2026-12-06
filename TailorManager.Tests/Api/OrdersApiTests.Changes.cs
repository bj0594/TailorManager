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

    [Fact]
    public async Task PatchOrdersDueDate_Workshop_ReturnsOkWithTheDate()
    {
        // Arrange: Ola sees that the fabric is late
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(21);

        // Act
        var response = await workshop.ChangeDueDateAsync(order.Id, dueDate);

        // Assert
        Assert.Equal(dueDate, (await response.ReadOrderAsync()).DueDate);
    }

    [Fact]
    public async Task PatchOrdersStatus_EitherPart_ReturnsOkWithTheStatus()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act: the work waits for the customer
        var response = await frontDesk.ChangeStatusAsync(order.Id, "WaitingForCustomer");

        // Assert
        Assert.Equal("WaitingForCustomer", (await response.ReadOrderAsync()).Status);
    }
}
