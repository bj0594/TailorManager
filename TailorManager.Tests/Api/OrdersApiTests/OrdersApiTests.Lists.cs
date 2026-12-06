using System.Net;
using System.Net.Http.Json;
using TailorManager.Core;

namespace TailorManager.Tests;

// The lists on the start pages (api.md, milestone 2): sorting, the queues, ready for a long time, and the fittings.
// The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Fact]
    public async Task GetOrders_SortNewest_ReturnsTheNewestFirst()
    {
        // Arrange: two orders, a moment apart
        var client = await _factory.LogInAsFrontDeskAsync();
        var older = await client.CreateOrderAsync();
        await Task.Delay(10);
        var newer = await client.CreateOrderAsync(Examples.OtherWorkDescription);

        // Act
        var response = await client.GetAsync("/orders?sort=newest");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var orders = (await response.Content.ReadFromJsonAsync<List<OrderResponse>>())!;
        Assert.Equal(new[] { newer.Id, older.Id }, orders.Select(o => o.Id));
    }

    [Fact]
    public async Task GetOrders_SortDueDate_PutsTheOrdersWithoutDueDateLast()
    {
        // Arrange: an order without a due date, and then one with
        var client = await _factory.LogInAsFrontDeskAsync();
        var withoutDueDate = await client.CreateOrderAsync();
        var customer = await client.CreateCustomerAsync();
        var lines = new[] { new { productId = ProductCatalog.BunadApron.Id, quantity = 1 } };
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2);
        var withDueDate = await (await client.PostAsJsonAsync("/orders", new { customerId = customer.Id, type = "NewGarment", workDescription = Examples.WorkDescription, lines, dueDate })).ReadOrderAsync();

        // Act
        var response = await client.GetAsync("/orders?sort=dueDate");

        // Assert
        var orders = (await response.Content.ReadFromJsonAsync<List<OrderResponse>>())!;
        Assert.Equal(new[] { withDueDate.Id, withoutDueDate.Id }, orders.Select(o => o.Id));
    }

    [Fact]
    public async Task GetOrdersSummary_OneSubmittedOrder_CountsItAsPayable()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        await client.CreateOrderAsync();

        // Act
        var response = await client.GetAsync("/orders/summary");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summary = (await response.Content.ReadFromJsonAsync<List<StatusCountResponse>>())!;
        Assert.Equal(new StatusCountResponse("Submitted", 1, 0), summary.Single(s => s.Status == "Submitted"));
    }

    [Fact]
    public async Task GetOrders_ReadyBefore_ReturnsOnlyTheOlderOnes()
    {
        // Arrange: an order that is ready now
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        await frontDesk.CreateOrderReadyForPickupAsync(workshop);
        var anHourAgo = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddHours(-1).ToString("O"));

        // Act
        var response = await frontDesk.GetAsync($"/orders?status=ReadyForPickup&readyBefore={anHourAgo}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty((await response.Content.ReadFromJsonAsync<List<OrderResponse>>())!);
    }

    [Fact]
    public async Task GetOrder_Started_HasTheStatusBeforeAndAfterInTheHistory()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderInProgressAsync(workshop);

        // Act
        var body = await (await frontDesk.GetAsync($"/orders/{order.Id}")).ReadOrderAsync();

        // Assert
        var entry = Assert.Single(body.History, h => h.Type == "StatusChanged");
        Assert.Equal("Submitted", entry.FromStatus);
        Assert.Equal("InProgress", entry.ToStatus);
    }
}
