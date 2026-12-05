using TailorManager.Core;

namespace TailorManager.Tests;

// Cancelling an order (milestone 3). The fields are in OrderServiceTests.cs.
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
}
