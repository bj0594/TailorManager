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
}
