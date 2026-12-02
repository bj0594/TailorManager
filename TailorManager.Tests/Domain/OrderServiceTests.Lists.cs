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

    [Fact]
    public void ListOrders_SortDueDate_LeavesOutDeliveredAndPutsNoDueDateLast()
    {
        // Arrange: two orders with a due date, one without, and one that is Delivered
        var customer = _app.AddCustomer();
        var today = DateOnly.FromDateTime(_app.Clock.Now.UtcDateTime);
        var later = _service.AddOrder(customer.Id, OrderType.NewGarment, Examples.WorkDescription, TestData.ManualLine(), null, today.AddDays(9), _app.Employee);
        var sooner = _service.AddOrder(customer.Id, OrderType.NewGarment, Examples.WorkDescription, TestData.ManualLine(), null, today.AddDays(2), _app.Employee);
        var withoutDueDate = _app.AddOrder();
        var delivered = _app.AddOrderReadyForPickup(agreedPrice: 0m);
        _service.MarkDelivered(delivered.Id, _app.Employee);

        // Act
        var orders = _service.ListOrders(new OrderFilter(Sort: OrderSort.DueDate));

        // Assert
        Assert.Equal(new[] { sooner.Id, later.Id, withoutDueDate.Id }, orders.Select(o => o.Id));
    }
}
