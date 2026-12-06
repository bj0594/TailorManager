using System.Net;
using System.Net.Http.Json;

namespace TailorManager.Tests;

// PATCH /orders/{orderId}/assign and the assigned orders (api.md, milestone 2). The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Fact]
    public async Task PatchOrdersAssign_Workshop_AssignsTheOrderToThem()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await workshop.PatchAsync($"/orders/{order.Id}/assign", null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Ola N.", (await response.ReadOrderAsync()).AssignedEmployeeName);
    }

    [Fact]
    public async Task PatchOrdersAssign_FrontDesk_ReturnsForbidden()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await frontDesk.PatchAsync($"/orders/{order.Id}/assign", null);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetOrders_AssignedToMe_ReturnsTheLoggedInEmployeesOrders()
    {
        // Arrange: one order Ola has taken, and one nobody has
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var mine = await frontDesk.CreateOrderAsync();
        await frontDesk.CreateOrderAsync(Examples.OtherWorkDescription);
        await workshop.PatchAsync($"/orders/{mine.Id}/assign", null);

        // Act
        var response = await workshop.GetAsync("/orders?assignedTo=me");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(mine.Id, Assert.Single((await response.Content.ReadFromJsonAsync<List<OrderResponse>>())!).Id);
    }

    [Fact]
    public async Task PatchOrdersAssign_DeliveredOrder_ReturnsConflict()
    {
        // Arrange: a free order that is delivered
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderReadyForPickupAsync(workshop, agreedPrice: 0m);
        await frontDesk.MarkDeliveredAsync(order.Id);

        // Act
        var response = await workshop.PatchAsync($"/orders/{order.Id}/assign", null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
