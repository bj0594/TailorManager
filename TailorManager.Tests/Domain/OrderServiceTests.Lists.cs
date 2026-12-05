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

    [Fact]
    public void GetQueueSummary_PayableAndCovered_CountsThemPerStatus()
    {
        // Arrange: two payable orders and a covered reclamation, all Submitted
        _app.AddOrder();
        var earlier = _app.AddOrder();
        var lines = new[] { new NewOrderLine(ProductCatalog.ShortenTrousers.Id, null, 1, null) };
        _service.AddOrder(earlier.CustomerId, OrderType.Reclamation, Examples.WorkDescription, lines, earlier.Id, null, _app.Employee);

        // Act
        var summary = _service.GetQueueSummary();

        // Assert: one row per status but Delivered and Cancelled
        Assert.Equal(Enum.GetValues<OrderStatus>().Length - 2, summary.Count);
        Assert.DoesNotContain(summary, s => s.Status == OrderStatus.Delivered);
        Assert.Equal(new StatusCount(OrderStatus.Submitted, 2, 1), summary.Single(s => s.Status == OrderStatus.Submitted));
    }

    [Fact]
    public void MarkReadyForPickup_Always_SetsReadyForPickupAt()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act
        var result = _service.MarkReadyForPickup(order.Id, _app.Employee);

        // Assert
        Assert.Equal(_app.Clock.Now, result.ReadyForPickupAt);
    }

    [Fact]
    public void ListOrders_ReadyForPickupBefore_ReturnsOnlyTheOlderOnes()
    {
        // Arrange: one order ready for 15 days, and one ready today
        var waiting = _app.AddOrderReadyForPickup();
        _app.Clock.Advance(TimeSpan.FromDays(15));
        _app.AddOrderReadyForPickup();

        // Act: ready for more than 14 days
        var orders = _service.ListOrders(new OrderFilter(ReadyForPickupBefore: _app.Clock.Now.AddDays(-14)));

        // Assert
        Assert.Equal(waiting.Id, Assert.Single(orders).Id);
    }

    [Fact]
    public void ListFittings_InThePeriod_ReturnsThemWithTheOrderNumberAndTheCustomer()
    {
        // Arrange: a fitting in two days, and one in five days
        var order = _app.AddOrderInProgress();
        var scheduledAt = _app.Clock.Now.AddDays(2);
        _service.ScheduleFitting(order.Id, scheduledAt, _app.Employee);
        var other = _app.AddOrderInProgress();
        _service.ScheduleFitting(other.Id, _app.Clock.Now.AddDays(5), _app.Employee);

        // Act
        var fittings = _service.ListFittings(scheduledAt.AddHours(-1), scheduledAt.AddHours(1));

        // Assert
        var fitting = Assert.Single(fittings);
        Assert.Equal(order.OrderNumber, fitting.OrderNumber);
        Assert.Equal(Examples.CustomerName, fitting.CustomerName);
        Assert.Equal(scheduledAt, fitting.ScheduledAt);
    }
}
