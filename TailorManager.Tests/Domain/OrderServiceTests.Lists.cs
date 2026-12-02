using TailorManager.Core;

namespace TailorManager.Tests;

// The lists on the start pages (§5, milestone 2): sorting, the queues, ready for a long time, and today's fittings.
// The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void ListOrders_SortNewest_ReturnsTheNewestFirst()
    {
        // Arrange: two orders, an hour apart
        var older = _app.AddOrder();
        _app.Clock.Advance(TimeSpan.FromHours(1));
        var newer = _app.AddOrder(workDescription: Examples.OtherWorkDescription);

        // Act
        var orders = _service.ListOrders(new OrderFilter(Sort: OrderSort.Newest));

        // Assert
        Assert.Equal(new[] { newer.Id, older.Id }, orders.Select(o => o.Id));
    }
}
