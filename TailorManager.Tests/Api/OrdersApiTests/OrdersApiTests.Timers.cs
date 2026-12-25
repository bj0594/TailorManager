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

    [Fact]
    public async Task PostOrdersTimersStop_RunningTimer_StopsIt()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);
        var started = await (await workshop.PostAsJsonAsync($"/orders/{order.Id}/timers", new { productId = ProductCatalog.TailoringByTheHour.Id })).ReadOrderAsync();

        // Act: right away, so under a quarter
        var response = await workshop.PostAsync($"/orders/{order.Id}/timers/{started.Timers!.Single().Id}/stop", null);

        // Assert
        var body = await response.ReadOrderAsync();
        Assert.False(body.Timers!.Single().IsRunning);
        Assert.Equal("InProgress", body.Status);
    }

    [Fact]
    public async Task PostOrdersTimers_AsFrontDesk_ReturnsForbidden()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var response = await frontDesk.PostAsJsonAsync($"/orders/{order.Id}/timers", new { productId = ProductCatalog.TailoringByTheHour.Id });

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
