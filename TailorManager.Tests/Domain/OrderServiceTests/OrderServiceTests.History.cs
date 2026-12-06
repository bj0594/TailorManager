using TailorManager.Core;

namespace TailorManager.Tests;

// The timeline (§5, milestone 2): what a line in the history stores. The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void StartOrder_Always_StoresTheStatusBeforeAndAfter()
    {
        // Arrange
        var order = _app.AddOrder();

        // Act
        var result = _service.StartOrder(order.Id, _app.Employee);

        // Assert
        var entry = Assert.Single(result.History, h => h.Type == ActivityType.StatusChanged);
        Assert.Equal(OrderStatus.Submitted, entry.FromStatus);
        Assert.Equal(OrderStatus.InProgress, entry.ToStatus);
    }
}
