using System.Net;
using System.Net.Http.Json;
using TailorManager.Core;

namespace TailorManager.Tests;

// The timer for work by the hour (api.md, milestone 4). The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Fact]
    public async Task PostOrdersTimers_HourlyProduct_ReturnsTheRunningTimer()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await workshop.PostAsJsonAsync($"/orders/{order.Id}/timers", new { productId = ProductCatalog.TailoringByTheHour.Id });

        // Assert
        var body = await response.ReadOrderAsync();
        var timer = Assert.Single(body.Timers!);
        Assert.True(timer.IsRunning);
        Assert.Equal(ProductCatalog.TailoringByTheHour.Price, timer.PricePerHour);
    }
}
