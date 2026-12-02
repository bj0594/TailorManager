using System.Net;
using System.Net.Http.Json;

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
}
