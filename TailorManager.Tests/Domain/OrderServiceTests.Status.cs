using TailorManager.Core;

namespace TailorManager.Tests;

// The status set by hand (milestone 3). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void ChangeStatus_ByHand_ChangesItWithAHistoryEntry()
    {
        // Arrange: the work waits for fabric, so Ola sets the order back to Submitted
        var order = _app.AddOrderInProgress();

        // Act
        var result = _service.ChangeStatus(order.Id, OrderStatus.Submitted, _app.Employee);

        // Assert
        Assert.Equal(OrderStatus.Submitted, result.Status);
        var entry = result.History.Last();
        Assert.Equal(OrderStatus.InProgress, entry.FromStatus);
        Assert.Equal(OrderStatus.Submitted, entry.ToStatus);
    }

    [Fact]
    public void ChangeStatus_ClosedSameDeliveredOrCancelled_ThrowsAndChangesNothing()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        var delivered = _app.AddDeliveredOrder();

        // Act + Assert: Delivered needs the payment, Cancelled a reason, and a closed order stays closed
        Assert.Throws<ArgumentException>(() => _service.ChangeStatus(order.Id, OrderStatus.Delivered, _app.Employee));
        Assert.Throws<ArgumentException>(() => _service.ChangeStatus(order.Id, OrderStatus.Cancelled, _app.Employee));
        Assert.Throws<ArgumentException>(() => _service.ChangeStatus(order.Id, OrderStatus.InProgress, _app.Employee));
        Assert.Throws<InvalidOrderStatusException>(() => _service.ChangeStatus(delivered.Id, OrderStatus.InProgress, _app.Employee));
        Assert.Equal(OrderStatus.InProgress, _service.GetOrder(order.Id).Status);
    }
}
