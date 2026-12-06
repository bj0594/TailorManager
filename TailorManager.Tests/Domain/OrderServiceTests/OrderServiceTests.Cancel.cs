using TailorManager.Core;

namespace TailorManager.Tests;

// Cancelling an order, and a new due date (milestone 3). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void CancelOrder_InProgress_SetsCancelledWithTheReason()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act
        var result = _service.CancelOrder(order.Id, Examples.CancelReason, _app.Employee);

        // Assert: the status change says why
        Assert.Equal(OrderStatus.Cancelled, result.Status);
        var entry = result.History.Last();
        Assert.Equal(OrderStatus.Cancelled, entry.ToStatus);
        Assert.Equal(Examples.CancelReason, entry.Note);
    }

    [Fact]
    public void CancelOrder_DeliveredOrCancelled_ThrowsInvalidOrderStatusException()
    {
        // Arrange
        var delivered = _app.AddDeliveredOrder();
        var cancelled = _service.CancelOrder(_app.AddOrder().Id, Examples.CancelReason, _app.Employee);

        // Act + Assert: a closed order stays closed
        Assert.Throws<InvalidOrderStatusException>(() => _service.CancelOrder(delivered.Id, Examples.CancelReason, _app.Employee));
        Assert.Throws<InvalidOrderStatusException>(() => _service.CancelOrder(cancelled.Id, Examples.CancelReason, _app.Employee));
        Assert.Equal(OrderStatus.Delivered, _service.GetOrder(delivered.Id).Status);
    }

    [Fact]
    public void CancelOrder_WithoutReason_ThrowsAndChangesNothing()
    {
        // Arrange
        var order = _app.AddOrder();

        // Act + Assert
        Assert.Throws<ArgumentException>(() => _service.CancelOrder(order.Id, " ", _app.Employee));
        Assert.Equal(OrderStatus.Submitted, _service.GetOrder(order.Id).Status);
    }

    [Fact]
    public void GetQueueSummary_Always_LeavesOutCancelled()
    {
        // Arrange
        _service.CancelOrder(_app.AddOrder().Id, Examples.CancelReason, _app.Employee);

        // Act
        var summary = _service.GetQueueSummary();

        // Assert: the queues are the work that is left
        Assert.DoesNotContain(summary, s => s.Status == OrderStatus.Cancelled);
    }

    [Fact]
    public void AssignToMe_Cancelled_ThrowsInvalidOrderStatusException()
    {
        // Arrange
        var order = _service.CancelOrder(_app.AddOrder().Id, Examples.CancelReason, _app.Employee);

        // Act + Assert
        var error = Assert.Throws<InvalidOrderStatusException>(() => _service.AssignToMe(order.Id, _app.Employee));
        Assert.Equal("The order is cancelled.", error.Message);
    }

    [Fact]
    public void ChangeDueDate_NewDate_StoresItWithAHistoryEntry()
    {
        // Arrange: the fabric is late, so the order is ready a week later
        var order = _app.AddOrderInProgress();
        var dueDate = new DateOnly(2026, 12, 11);

        // Act
        var result = _service.ChangeDueDate(order.Id, dueDate, _app.Employee);

        // Assert
        Assert.Equal(dueDate, result.DueDate);
        Assert.Equal("11.12.2026", Assert.Single(result.History, h => h.Type == ActivityType.DueDateChanged).Note);
    }

    [Fact]
    public void ChangeDueDate_PassedOrClosed_ThrowsAndChangesNothing()
    {
        // Arrange: the test clock is 2 November 2026
        var order = _app.AddOrder();
        var delivered = _app.AddDeliveredOrder();

        // Act + Assert
        Assert.Throws<ArgumentException>(() => _service.ChangeDueDate(order.Id, new DateOnly(2026, 11, 1), _app.Employee));
        Assert.Throws<InvalidOrderStatusException>(() => _service.ChangeDueDate(delivered.Id, new DateOnly(2026, 12, 11), _app.Employee));
        Assert.Null(_service.GetOrder(order.Id).DueDate);
    }
}
