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

    [Fact]
    public void StartTimer_ProductNotByTheHour_ThrowsArgumentException()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act + Assert: a fixed price is not measured in time
        Assert.Throws<ArgumentException>(() => _service.StartTimer(order.Id, ProductCatalog.ShortenTrousers.Id, _app.Employee));
    }

    [Fact]
    public void StartTimer_TimerAlreadyRunning_ThrowsInvalidOperationException()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        _service.StartTimer(order.Id, ProductCatalog.TailoringByTheHour.Id, _app.Employee);

        // Act + Assert: one timer at a time, so the same time is not charged twice
        Assert.Throws<InvalidOperationException>(() => _service.StartTimer(order.Id, ProductCatalog.EmbroideryByTheHour.Id, _app.Employee));
    }

    [Fact]
    public void StopTimer_After50Minutes_AsksTheCustomerForThreeQuarters()
    {
        // Arrange: 50 minutes of tailoring work at 800 kr an hour
        var order = _app.AddOrderInProgress();
        var timerId = _service.StartTimer(order.Id, ProductCatalog.TailoringByTheHour.Id, _app.Employee).Timers.Single().Id;
        _app.Clock.Advance(TimeSpan.FromMinutes(50));

        // Act
        var result = _service.StopTimer(order.Id, timerId, _app.Employee);

        // Assert: three whole quarters, 600 kr, and the customer is asked before it is added
        var timer = result.Timers.Single();
        Assert.Equal(_app.Clock.Now, timer.StoppedAt);
        var request = Assert.Single(result.CustomerDecisionRequests);
        Assert.Equal(3 * 800m / 4, request.ProposedPriceAdjustment);
        Assert.Equal(ProductCatalog.TailoringByTheHour.Id, request.ProductId);
        Assert.Equal(request.Id, timer.DecisionRequestId);
        Assert.Equal(OrderStatus.WaitingForCustomer, result.Status);
    }

    [Fact]
    public void StopTimer_Under15Minutes_StopsWithoutAskingTheCustomer()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        var timerId = _service.StartTimer(order.Id, ProductCatalog.TailoringByTheHour.Id, _app.Employee).Timers.Single().Id;
        _app.Clock.Advance(TimeSpan.FromMinutes(14));

        // Act
        var result = _service.StopTimer(order.Id, timerId, _app.Employee);

        // Assert: no whole quarter, so nothing to charge, and the work goes on
        Assert.NotNull(result.Timers.Single().StoppedAt);
        Assert.Empty(result.CustomerDecisionRequests);
        Assert.Equal(OrderStatus.InProgress, result.Status);
    }

    [Fact]
    public void StopTimer_AlreadyStopped_ThrowsInvalidOperationException()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        var timerId = _service.StartTimer(order.Id, ProductCatalog.TailoringByTheHour.Id, _app.Employee).Timers.Single().Id;
        _app.Clock.Advance(TimeSpan.FromMinutes(50));
        _service.StopTimer(order.Id, timerId, _app.Employee);

        // Act + Assert: a second stop would ask the customer twice
        Assert.Throws<InvalidOperationException>(() => _service.StopTimer(order.Id, timerId, _app.Employee));
    }

    [Fact]
    public void RecordCustomerDecision_ApprovedTimer_AddsTheHoursAsALine()
    {
        // Arrange: 50 minutes stopped, and the customer's written answer
        var order = _app.AddOrderInProgress();
        var timerId = _service.StartTimer(order.Id, ProductCatalog.TailoringByTheHour.Id, _app.Employee).Timers.Single().Id;
        _app.Clock.Advance(TimeSpan.FromMinutes(50));
        var requestId = _service.StopTimer(order.Id, timerId, _app.Employee).CustomerDecisionRequests.Single().Id;
        var responseId = _app.AddCustomerResponse(order.Id);

        // Act
        var result = _service.RecordCustomerDecision(order.Id, requestId, responseId, true, _app.Employee);

        // Assert: the line says how many hours, so the customer sees what the price is for
        var line = Assert.Single(result.Lines, l => l.DecisionRequestId == requestId);
        Assert.Equal("Tailoring work, per hour, 0.75 h", line.Description);
        Assert.Equal(600m, line.UnitPrice);
        Assert.Equal(Examples.AgreedPrice + 600m, result.CurrentAgreedPrice);
    }

    [Fact]
    public void MarkReadyForPickup_TimerRunning_ThrowsInvalidOperationException()
    {
        // Arrange: the timer is still running
        var order = _app.AddOrderInProgress();
        _service.StartTimer(order.Id, ProductCatalog.TailoringByTheHour.Id, _app.Employee);

        // Act + Assert: the time would never be charged
        var error = Assert.Throws<InvalidOperationException>(() => _service.MarkReadyForPickup(order.Id, _app.Employee));
        Assert.Equal("Stop the timer first.", error.Message);
    }

    [Fact]
    public void ChangeStatus_ReadyForPickupWithTimerRunning_ThrowsInvalidOperationException()
    {
        // Arrange: the timer is still running
        var order = _app.AddOrderInProgress();
        _service.StartTimer(order.Id, ProductCatalog.TailoringByTheHour.Id, _app.Employee);

        // Act + Assert: the time would never be charged
        var error = Assert.Throws<InvalidOperationException>(() => _service.ChangeStatus(order.Id, OrderStatus.ReadyForPickup, _app.Employee));
        Assert.Equal("Stop the timer first.", error.Message);
    }

    [Fact]
    public void CancelOrder_TimerRunning_ThrowsInvalidOperationException()
    {
        // Arrange: the timer is still running
        var order = _app.AddOrderInProgress();
        _service.StartTimer(order.Id, ProductCatalog.TailoringByTheHour.Id, _app.Employee);

        // Act + Assert: the time would never be charged
        var error = Assert.Throws<InvalidOperationException>(() => _service.CancelOrder(order.Id, Examples.CancelReason, _app.Employee));
        Assert.Equal("Stop the timer first.", error.Message);
    }
}
