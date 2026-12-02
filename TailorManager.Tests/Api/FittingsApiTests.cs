using System.Net;
using System.Net.Http.Json;

namespace TailorManager.Tests;

// GET /fittings (api.md, milestone 2): the fittings in a period, for the FrontDesk start page.
public class FittingsApiTests : ApiTestBase
{
    [Fact]
    public async Task GetFittings_ThePeriod_ReturnsTheFittingWithTheOrderNumber()
    {
        // Arrange: an order waiting for a fitting tomorrow
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderWaitingForFittingAsync(workshop);
        var from = Uri.EscapeDataString(DateTimeOffset.UtcNow.ToString("O"));
        var to = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddDays(7).ToString("O"));

        // Act
        var response = await frontDesk.GetAsync($"/fittings?from={from}&to={to}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var fitting = Assert.Single((await response.Content.ReadFromJsonAsync<List<FittingOverviewResponse>>())!);
        Assert.Equal(order.OrderNumber, fitting.OrderNumber);
        Assert.Equal(Examples.CustomerName, fitting.CustomerName);
    }
}
