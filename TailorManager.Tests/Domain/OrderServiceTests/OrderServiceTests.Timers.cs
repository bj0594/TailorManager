using TailorManager.Core;

namespace TailorManager.Tests;

// The timer for work by the hour (milestone 4). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void StartTimer_HourlyProduct_StartsATimer()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act
        var result = _service.StartTimer(order.Id, ProductCatalog.TailoringByTheHour.Id, _app.Employee);

        // Assert: the product's name and price per hour, who started it, and when
        var timer = Assert.Single(result.Timers);
        Assert.Equal(ProductCatalog.TailoringByTheHour.Name, timer.ProductName);
        Assert.Equal(ProductCatalog.TailoringByTheHour.Price, timer.PricePerHour);
        Assert.Equal(Examples.EmployeeDisplayName, timer.EmployeeName);
        Assert.Equal(_app.Clock.Now, timer.StartedAt);
        Assert.Null(timer.StoppedAt);
    }

    [Fact]
    public void StartTimer_OrderNotInProgress_ThrowsInvalidOrderStatusException()
    {
        // Arrange: the work has not started
        var order = _app.AddOrder();

        // Act + Assert
        Assert.Throws<InvalidOrderStatusException>(() => _service.StartTimer(order.Id, ProductCatalog.TailoringByTheHour.Id, _app.Employee));
    }
}
