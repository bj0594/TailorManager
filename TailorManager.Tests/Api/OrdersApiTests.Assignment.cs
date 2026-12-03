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
}
